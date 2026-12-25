using System.Security.Claims;
using System.Data;
using Ashkan.Pharmacy.Domain;
using Ashkan.Pharmacy.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Pharmacy.Api.Controllers;

[ApiController, Authorize, Route("api/returns")]
public sealed class ReturnsController(PharmacyDbContext db) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    [HttpGet("mine")]
    public async Task<IActionResult> Mine() => Ok(await db.SalesReturns.AsNoTracking().Where(x => x.UserId == UserId)
        .Include(x => x.Lines).OrderByDescending(x => x.CreatedAtUtc)
        .Select(x => new { x.Id, x.ReturnNumber, x.OrderId, x.Status, x.Reason, x.RefundAmount, x.CreatedAtUtc, lines = x.Lines.Select(l => new { l.ProductId, l.Quantity, l.UnitRefund }) }).ToListAsync());

    [HttpPost]
    public async Task<IActionResult> RequestReturn(ReturnRequest request)
    {
        if (request.Lines is null || request.Lines.Count == 0 || request.Lines.Count > 30 || string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Length > 1000)
            return BadRequest(new { message = "اقلام مرجوعی و دلیل درخواست معتبر نیستند." });
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var order = await db.Orders.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == request.OrderId && x.UserId == UserId);
        if (order is null) return NotFound(new { message = "سفارش یافت نشد." });
        if (order.Status != "Completed") return Conflict(new { message = "درخواست مرجوعی فقط برای سفارش تکمیل‌شده قابل ثبت است." });
        var ids = request.Lines.Select(x => x.OrderItemId).Distinct().ToArray();
        if (ids.Length != request.Lines.Count || request.Lines.Any(x => x.Quantity <= 0)) return BadRequest(new { message = "تعداد یا اقلام تکراری نامعتبر است." });
        var selected = order.Items.Where(x => ids.Contains(x.Id)).ToDictionary(x => x.Id);
        if (selected.Count != ids.Length) return BadRequest(new { message = "یک یا چند قلم متعلق به این سفارش نیست." });
        foreach (var line in request.Lines)
        {
            var alreadyRequested = await db.SalesReturnLines.Where(x => x.OrderItemId == line.OrderItemId && x.SalesReturn.Status != "Rejected").SumAsync(x => (int?)x.Quantity) ?? 0;
            if (alreadyRequested + line.Quantity > selected[line.OrderItemId].Quantity)
                return Conflict(new { message = "تعداد مرجوعی از تعداد خریداری‌شده بیشتر است." });
        }
        var entity = new SalesReturn { ReturnNumber = $"RET-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(100,999)}", OrderId = order.Id, UserId = UserId, Reason = request.Reason.Trim(), Status = "Requested" };
        foreach (var line in request.Lines)
        {
            var item = selected[line.OrderItemId];
            var discountFactor = order.Subtotal <= 0 ? 1m : Math.Clamp((order.Subtotal - order.DiscountAmount) / order.Subtotal, 0m, 1m);
            var refundableUnit = decimal.Round(item.UnitPrice * discountFactor, 2, MidpointRounding.AwayFromZero);
            entity.Lines.Add(new SalesReturnLine { OrderItemId = item.Id, ProductId = item.ProductId, Quantity = line.Quantity, UnitRefund = refundableUnit });
        }
        entity.RefundAmount = entity.Lines.Sum(x => x.Quantity * x.UnitRefund);
        db.SalesReturns.Add(entity);
        db.AuditEvents.Add(Audit("ReturnRequested", "SalesReturn", entity.ReturnNumber, $"OrderId={order.Id}; Amount={entity.RefundAmount}"));
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return Ok(new { entity.Id, entity.ReturnNumber, entity.Status, entity.RefundAmount, message = "درخواست ثبت شد و پس از بررسی کارشناسی تعیین تکلیف می‌شود." });
    }

    [HttpGet("admin"), Authorize(Roles = "Admin,Pharmacist")]
    public async Task<IActionResult> All([FromQuery] string? status) 
    {
        var query = db.SalesReturns.AsNoTracking().Include(x => x.Lines).AsQueryable();
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
        return Ok(await query.OrderByDescending(x => x.CreatedAtUtc).Take(300).Select(x => new { x.Id, x.ReturnNumber, x.OrderId, x.UserId, x.Status, x.Reason, x.RefundAmount, x.CreatedAtUtc, lines = x.Lines.Select(l => new { l.Id, l.OrderItemId, l.ProductId, l.Quantity, l.UnitRefund }) }).ToListAsync());
    }

    [HttpPost("admin/{id:int}/decision"), Authorize(Roles = "Admin,Pharmacist")]
    public async Task<IActionResult> Decide(int id, ReturnDecision decision)
    {
        if (decision.Decision is not ("Approve" or "Reject") || (decision.Note?.Length ?? 0) > 1000)
            return BadRequest(new { message = "تصمیم یا توضیحات معتبر نیست." });
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var item = await db.SalesReturns.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound();
        if (item.Status != "Requested") return Conflict(new { message = "این درخواست قبلاً تعیین تکلیف شده است." });
        if (decision.Decision == "Reject") item.Status = "Rejected";
        else
        {
            item.Status = decision.Restock ? "ApprovedRestock" : "ApprovedRefundPending";
            if (decision.Restock)
            {
                foreach (var line in item.Lines)
                {
                    // Returned goods are not placed into saleable stock automatically.
                    // A quarantined, zero-cost layer prevents accidental sale until staff inspect it.
                    var quarantine = await db.Warehouses.FirstOrDefaultAsync(x => x.Code == "RETURNS-QUARANTINE");
                    if (quarantine is not null)
                    {
                        var batch = new InventoryBatch { ProductId = line.ProductId, WarehouseId = quarantine.Id, BatchNumber = $"RET-{item.Id}-{line.Id}", Quantity = line.Quantity, UnitCost = 0m, Notes = "مرجوعی؛ نیازمند بازرسی پیش از عرضه" };
                        db.InventoryBatches.Add(batch); await db.SaveChangesAsync();
                        db.StockMovements.Add(new StockMovement { ProductId = line.ProductId, WarehouseId = quarantine.Id, BatchId = batch.Id, QuantityChange = line.Quantity, MovementType = "ReturnQuarantine", Reference = item.ReturnNumber, Notes = "ورود مرجوعی به قرنطینه؛ غیرقابل عرضه تا تأیید", ActorUserId = UserId });
                    }
                }
            }
        }
        item.ProcessedAtUtc = DateTime.UtcNow; item.ProcessedByUserId = UserId;
        db.AuditEvents.Add(Audit("Return" + item.Status, "SalesReturn", item.ReturnNumber, decision.Note));
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return Ok(new { item.Id, item.Status, item.RefundAmount, message = item.Status == "ApprovedRefundPending" ? "مرجوعی تأیید شد؛ استرداد وجه باید از مسیر پرداخت واقعی انجام شود." : "تصمیم ثبت شد." });
    }


    [HttpPost("admin/{id:int}/release"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> ReleaseQuarantined(int id)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var ret = await db.SalesReturns.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id);
        if (ret is null) return NotFound();
        if (ret.Status != "ApprovedRestock") return Conflict(new { message = "فقط مرجوعی تأییدشده برای بازبینی انبار قابل آزادسازی است." });
        var quarantine = await db.Warehouses.FirstOrDefaultAsync(x => x.Code == "RETURNS-QUARANTINE");
        var main = await db.Warehouses.FirstOrDefaultAsync(x => x.Code == "MAIN" && x.IsActive);
        if (quarantine is null || main is null) return Conflict(new { message = "انبار قرنطینه یا انبار اصلی تعریف نشده است." });
        foreach (var line in ret.Lines)
        {
            var batchCode = $"RET-{ret.Id}-{line.Id}";
            var quarantinedBatch = await db.InventoryBatches.FirstOrDefaultAsync(x => x.WarehouseId == quarantine.Id && x.BatchNumber == batchCode);
            if (quarantinedBatch is null || quarantinedBatch.Quantity < line.Quantity) return Conflict(new { message = "موجودی قرنطینه برای این مرجوعی کافی نیست." });
            var allocations = await db.SaleCostAllocations.Where(x => x.OrderItemId == line.OrderItemId).OrderBy(x => x.CreatedAtUtc).ThenBy(x => x.Id).ToListAsync();
            quarantinedBatch.Quantity -= line.Quantity;
            var remainingToRelease = line.Quantity;
            var part = 0;
            foreach (var allocation in allocations)
            {
                if (remainingToRelease == 0) break;
                var quantity = Math.Min(remainingToRelease, allocation.Quantity);
                var originalLayer = allocation.CostLayerId.HasValue ? await db.FifoCostLayers.FirstOrDefaultAsync(x => x.Id == allocation.CostLayerId.Value) : null;
                var releasedBatch = new InventoryBatch { ProductId = line.ProductId, WarehouseId = main.Id, BatchNumber = $"{batchCode}-OK-{++part}", ExpiryDate = originalLayer?.ExpiryDate, Quantity = quantity, UnitCost = allocation.UnitCost, Notes = "مرجوعی پس از بازرسی؛ بهای متناظر با تخصیص FIFO فروش" };
                db.InventoryBatches.Add(releasedBatch);
                await db.SaveChangesAsync();
                db.FifoCostLayers.Add(new FifoCostLayer { ProductId = line.ProductId, WarehouseId = main.Id, BatchId = releasedBatch.Id, SourceReference = ret.ReturnNumber, OriginalQuantity = quantity, RemainingQuantity = quantity, UnitCost = allocation.UnitCost, ExpiryDate = originalLayer?.ExpiryDate });
                db.StockMovements.Add(new StockMovement { ProductId = line.ProductId, WarehouseId = main.Id, BatchId = releasedBatch.Id, QuantityChange = quantity, MovementType = "ReturnReleased", Reference = ret.ReturnNumber, Notes = "آزادسازی پس از بازرسی مرجوعی با بهای FIFO متناظر", ActorUserId = UserId });
                remainingToRelease -= quantity;
            }
            if (remainingToRelease > 0)
            {
                var fallbackBatch = new InventoryBatch { ProductId = line.ProductId, WarehouseId = main.Id, BatchNumber = $"{batchCode}-OK-UNKNOWN", Quantity = remainingToRelease, UnitCost = 0m, Notes = "بهای خرید تاریخی نامشخص؛ نیازمند بررسی مالی" };
                db.InventoryBatches.Add(fallbackBatch);
                await db.SaveChangesAsync();
                db.FifoCostLayers.Add(new FifoCostLayer { ProductId = line.ProductId, WarehouseId = main.Id, BatchId = fallbackBatch.Id, SourceReference = ret.ReturnNumber, OriginalQuantity = remainingToRelease, RemainingQuantity = remainingToRelease, UnitCost = 0m });
                db.StockMovements.Add(new StockMovement { ProductId = line.ProductId, WarehouseId = main.Id, BatchId = fallbackBatch.Id, QuantityChange = remainingToRelease, MovementType = "ReturnReleasedUncosted", Reference = ret.ReturnNumber, Notes = "آزادسازی مرجوعی با بهای تاریخی نامشخص", ActorUserId = UserId });
            }
            var product = await db.Products.FirstAsync(x => x.Id == line.ProductId);
            product.StockQuantity += line.Quantity;
        }
        ret.Status = "Restocked"; ret.ProcessedAtUtc = DateTime.UtcNow;
        db.AuditEvents.Add(Audit("ReturnReleasedToSaleableStock", "SalesReturn", ret.ReturnNumber, "Released after inspection"));
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return Ok(new { ret.Id, ret.Status, message = "کالاهای بازرسی‌شده به موجودی قابل فروش منتقل شدند." });
    }

    private AuditEvent Audit(string action, string type, string id, string? details) => new() { ActorUserId = UserId, Action = action, EntityType = type, EntityId = id, Details = details, IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() };
}

[ApiController, Authorize(Roles = "Admin"), Route("api/admin/audit")]
public sealed class AuditController(PharmacyDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? actor, [FromQuery] string? action, [FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var q = db.AuditEvents.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(actor)) q = q.Where(x => x.ActorUserId == actor);
        if (!string.IsNullOrWhiteSpace(action)) q = q.Where(x => x.Action == action);
        if (from.HasValue) q = q.Where(x => x.CreatedAtUtc >= from.Value);
        if (to.HasValue) q = q.Where(x => x.CreatedAtUtc < to.Value.AddDays(1));
        return Ok(await q.OrderByDescending(x => x.CreatedAtUtc).Take(500).Select(x => new { x.Id, x.ActorUserId, x.Action, x.EntityType, x.EntityId, x.Details, x.IpAddress, x.CreatedAtUtc }).ToListAsync());
    }
}

public sealed record ReturnLineRequest(int OrderItemId, int Quantity);
public sealed record ReturnRequest(int OrderId, string Reason, List<ReturnLineRequest> Lines);
public sealed record ReturnDecision(string Decision, bool Restock, string? Note);
