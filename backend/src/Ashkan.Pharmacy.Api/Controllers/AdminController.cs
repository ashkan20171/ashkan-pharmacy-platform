using Ashkan.Pharmacy.Domain;
using Ashkan.Pharmacy.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Pharmacy.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Pharmacist")]
[Route("api/admin")]
public sealed class AdminController(PharmacyDbContext db, IWebHostEnvironment env) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        var today = DateTime.UtcNow.Date;
        var orders = db.Orders.AsNoTracking();
        return Ok(new
        {
            products = await db.Products.CountAsync(x => x.IsActive),
            lowStock = await db.Products.CountAsync(x => x.IsActive && x.StockQuantity <= 5),
            orders = await orders.CountAsync(),
            pendingOrders = await orders.CountAsync(x => x.Status == "PendingReview" || x.Status == "Processing"),
            pendingPrescriptions = await db.Prescriptions.CountAsync(x => x.Status == "Submitted"),
            customers = await db.Users.CountAsync(),
            todayRevenue = await orders.Where(x => x.CreatedAtUtc >= today && x.Status != "Cancelled").SumAsync(x => (decimal?)x.Total) ?? 0m,
            recentOrders = await orders.OrderByDescending(x => x.CreatedAtUtc).Take(8)
                .Select(x => new { x.Id, x.OrderNumber, x.RecipientName, x.Total, x.Status, x.CreatedAtUtc }).ToListAsync()
        });
    }

    [HttpGet("products")]
    public async Task<IActionResult> Products([FromQuery] string? search)
    {
        var query = db.Products.AsNoTracking().Include(x => x.Category).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(x => x.Name.Contains(search) || x.SKU!.Contains(search) || x.Brand.Contains(search));
        return Ok(await query.OrderBy(x => x.Name).Take(200)
            .Select(x => new { x.Id, x.Name, x.Slug, x.Brand, x.Price, x.StockQuantity, x.IsActive, x.RequiresPrescription, category = x.Category!.Name })
            .ToListAsync());
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("products/{id:int}/inventory")]
    public async Task<IActionResult> UpdateInventory(int id, InventoryUpdate request)
    {
        if (request.StockQuantity < 0) return BadRequest(new { message = "موجودی نمی‌تواند منفی باشد." });
        var product = await db.Products.FindAsync(id);
        if (product is null) return NotFound();
        var delta = request.StockQuantity - product.StockQuantity;
        product.StockQuantity = request.StockQuantity;
        if (delta != 0)
        {
            var warehouse = await db.Warehouses.OrderBy(x => x.Id).FirstOrDefaultAsync();
            if (warehouse is null) return Conflict(new { message = "ابتدا یک انبار تعریف کنید." });
            db.StockMovements.Add(new StockMovement { ProductId = product.Id, WarehouseId = warehouse.Id, QuantityChange = delta, MovementType = "Adjustment", Notes = "اصلاح موجودی از صفحه محصولات", ActorUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "" });
        }
        await db.SaveChangesAsync();
        return Ok(new { product.Id, product.StockQuantity });
    }

    [HttpGet("orders")]
    public async Task<IActionResult> Orders([FromQuery] string? status)
    {
        var query = db.Orders.AsNoTracking().Include(x => x.Items).AsQueryable();
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
        return Ok(await query.OrderByDescending(x => x.CreatedAtUtc).Take(200).Select(x => new
        {
            x.Id, x.OrderNumber, x.RecipientName, x.PhoneNumber, x.ShippingAddress,
            x.Subtotal, x.ShippingAmount, x.Total, x.Status, x.CreatedAtUtc,
            items = x.Items.Select(i => new { i.ProductName, i.Quantity, i.UnitPrice })
        }).ToListAsync());
    }

    [HttpPatch("orders/{id:int}/status")]
    public async Task<IActionResult> UpdateOrderStatus(int id, StatusUpdate request)
    {
        var allowed = new[] { "Processing", "ReadyForDispatch", "Shipped", "Completed", "Cancelled" };
        if (!allowed.Contains(request.Status)) return BadRequest(new { message = "وضعیت سفارش معتبر نیست." });
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var order = await db.Orders.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id);
        if (order is null) return NotFound();
        if (order.Status is "Completed" or "Cancelled") return Conflict(new { message = "سفارش نهایی‌شده قابل تغییر نیست." });
        if (request.Status == "Cancelled" && order.Status is not ("Processing" or "ReadyForDispatch" or "PendingReview"))
            return Conflict(new { message = "سفارش پس از ارسال قابل لغو از این پنل نیست." });
        order.Status = request.Status;
        if (request.Status == "Cancelled")
        {
            foreach (var line in order.Items)
            {
                var product = await db.Products.FirstOrDefaultAsync(x => x.Id == line.ProductId);
                if (product is not null) product.StockQuantity += line.Quantity;
                var allocations = await db.SaleCostAllocations.Where(x => x.OrderItemId == line.Id).ToListAsync();
                foreach (var allocation in allocations.Where(x => x.CostLayerId.HasValue))
                {
                    var layer = await db.FifoCostLayers.FirstOrDefaultAsync(x => x.Id == allocation.CostLayerId!.Value);
                    if (layer is null) continue;
                    layer.RemainingQuantity += allocation.Quantity;
                    if (layer.BatchId.HasValue)
                    {
                        var batch = await db.InventoryBatches.FirstOrDefaultAsync(x => x.Id == layer.BatchId.Value);
                        if (batch is not null) batch.Quantity += allocation.Quantity;
                    }
                    db.StockMovements.Add(new StockMovement { ProductId = line.ProductId, WarehouseId = layer.WarehouseId, BatchId = layer.BatchId, QuantityChange = allocation.Quantity, MovementType = "SaleCancellation", Reference = order.OrderNumber, Notes = "بازگشت لایه FIFO به‌دلیل لغو سفارش", ActorUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "" });
                }
            }
        }
        var payment = await db.PaymentTransactions.FirstOrDefaultAsync(x => x.OrderId == order.Id);
        if (payment is not null && request.Status == "Cancelled") payment.Status = "Cancelled";
        if (payment is not null && request.Status == "Completed" && payment.Provider == "CashOnDelivery")
        {
            payment.Status = "PaidOnDelivery";
            var cash = await db.FinancialAccounts.FirstOrDefaultAsync(x => x.Code == "CASH" && x.IsActive);
            var sales = await db.FinancialAccounts.FirstOrDefaultAsync(x => x.Code == "SALES" && x.IsActive);
            if (cash is not null && sales is not null && !await db.JournalEntries.AnyAsync(x => x.SourceType == "OrderSettlement" && x.SourceReference == order.OrderNumber))
            {
                var journal = new JournalEntry { EntryNumber = $"SAL-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(100,999)}", Description = $"ثبت فروش سفارش {order.OrderNumber}", SourceType = "OrderSettlement", SourceReference = order.OrderNumber, CreatedByUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "" };
                journal.Lines.Add(new JournalLine { FinancialAccountId = cash.Id, Debit = order.Total, Memo = "دریافت وجه نقد در محل" });
                journal.Lines.Add(new JournalLine { FinancialAccountId = sales.Id, Credit = order.Total, Memo = "درآمد فروش" });
                db.JournalEntries.Add(journal);
            }
        }
        db.CustomerNotifications.Add(new CustomerNotification { UserId = order.UserId, Title = "به‌روزرسانی سفارش",
            Message = $"وضعیت سفارش {order.OrderNumber} به «{request.Status}» تغییر کرد.", Type = "Order", RelatedOrderId = order.Id });
        db.AuditEvents.Add(new AuditEvent { ActorUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "", Action = "OrderStatusChanged", EntityType = "Order", EntityId = order.Id.ToString(), Details = $"Status={request.Status}; Order={order.OrderNumber}", IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Ok(new { order.Id, order.Status });
    }

    [HttpGet("prescriptions")]
    public async Task<IActionResult> Prescriptions([FromQuery] string? status)
    {
        var query = db.Prescriptions.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
        return Ok(await query.OrderByDescending(x => x.CreatedAtUtc).Take(200)
            .Select(x => new { x.Id, x.UserId, x.OriginalFileName, x.ContentType, x.SizeBytes, x.Status, x.PharmacistNote, x.CreatedAtUtc })
            .ToListAsync());
    }

    [HttpPatch("prescriptions/{id:int}/review")]
    public async Task<IActionResult> ReviewPrescription(int id, PrescriptionReview request)
    {
        if (request.Status is not ("Approved" or "Rejected") || (request.Note?.Length ?? 0) > 1000)
            return BadRequest(new { message = "نتیجه بررسی یا یادداشت معتبر نیست." });
        var item = await db.Prescriptions.FindAsync(id);
        if (item is null) return NotFound();
        if (item.Status != "Submitted") return Conflict(new { message = "این نسخه قبلاً بررسی شده است." });
        item.Status = request.Status;
        item.PharmacistNote = request.Note?.Trim();
        db.CustomerNotifications.Add(new CustomerNotification { UserId = item.UserId, Title = "نتیجه بررسی نسخه",
            Message = request.Status == "Approved" ? "نسخه شما توسط داروساز تأیید شد." : "نسخه شما توسط داروساز رد شد. برای جزئیات با داروخانه تماس بگیرید.",
            Type = "Prescription" });
        await db.SaveChangesAsync();
        return Ok(new { item.Id, item.Status, item.PharmacistNote });
    }

    [HttpGet("prescriptions/{id:int}/file")]
    public async Task<IActionResult> PrescriptionFile(int id)
    {
        var item = await db.Prescriptions.FindAsync(id);
        if (item is null) return NotFound();
        var path = Path.Combine(env.ContentRootPath, "App_Data", "prescriptions", item.StoredFileName);
        if (!System.IO.File.Exists(path)) return NotFound();
        return PhysicalFile(path, item.ContentType, item.OriginalFileName);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("coupons")]
    public async Task<IActionResult> Coupons() =>
        Ok(await db.Coupons.AsNoTracking().OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new { x.Id, x.Code, x.DiscountType, x.DiscountValue, x.MaximumDiscount, x.MinimumOrderAmount, x.UsageLimit, x.UsageCount, x.StartsAtUtc, x.ExpiresAtUtc, x.IsActive })
            .ToListAsync());

    [Authorize(Roles = "Admin")]
    [HttpPost("coupons")]
    public async Task<IActionResult> CreateCoupon(CouponCreate request)
    {
        var code = request.Code?.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code) || code.Length > 40 ||
            request.DiscountType is not ("Percent" or "Fixed") || request.DiscountValue <= 0 ||
            (request.DiscountType == "Percent" && request.DiscountValue > 100) ||
            request.MinimumOrderAmount < 0 || request.UsageLimit is <= 0 ||
            (request.MaximumDiscount.HasValue && request.MaximumDiscount.Value <= 0) ||
            (request.StartsAtUtc.HasValue && request.ExpiresAtUtc.HasValue && request.StartsAtUtc >= request.ExpiresAtUtc) ||
            await db.Coupons.AnyAsync(x => x.Code == code))
            return BadRequest(new { message = "اطلاعات کد تخفیف نامعتبر یا تکراری است." });
        var coupon = new Coupon { Code = code, DiscountType = request.DiscountType, DiscountValue = request.DiscountValue,
            MaximumDiscount = request.MaximumDiscount, MinimumOrderAmount = request.MinimumOrderAmount,
            UsageLimit = request.UsageLimit, StartsAtUtc = request.StartsAtUtc, ExpiresAtUtc = request.ExpiresAtUtc, IsActive = true };
        db.Coupons.Add(coupon);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Coupons), new { id = coupon.Id }, new { coupon.Id, coupon.Code });
    }

}

public sealed record InventoryUpdate(int StockQuantity);
public sealed record StatusUpdate(string Status);
public sealed record PrescriptionReview(string Status, string? Note);
public sealed record CouponCreate(string Code, string DiscountType, decimal DiscountValue, decimal? MaximumDiscount, decimal MinimumOrderAmount, int? UsageLimit, DateTime? StartsAtUtc, DateTime? ExpiresAtUtc);
