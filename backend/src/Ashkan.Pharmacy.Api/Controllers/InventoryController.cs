using System.Data;
using Ashkan.Pharmacy.Domain;
using Ashkan.Pharmacy.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Ashkan.Pharmacy.Api.Controllers;

[ApiController, Authorize(Roles = "Admin,Pharmacist"), Route("api/admin/inventory")]
public sealed class InventoryController(PharmacyDbContext db) : ControllerBase
{
    [HttpGet("warehouses")]
    public async Task<IActionResult> Warehouses() => Ok(await db.Warehouses.AsNoTracking().OrderBy(x => x.Name).ToListAsync());

    [HttpPost("warehouses")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateWarehouse(WarehouseRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Code)) return BadRequest(new { message = "نام و کد انبار الزامی است." });
        var code = request.Code.Trim().ToUpperInvariant();
        if (await db.Warehouses.AnyAsync(x => x.Code == code)) return Conflict(new { message = "کد انبار تکراری است." });
        var entity = new Warehouse { Name = request.Name.Trim(), Code = code, Address = request.Address?.Trim() };
        db.Warehouses.Add(entity); await db.SaveChangesAsync(); return CreatedAtAction(nameof(Warehouses), new { id = entity.Id }, entity);
    }

    [HttpGet("suppliers")]
    public async Task<IActionResult> Suppliers() => Ok(await db.Suppliers.AsNoTracking().OrderBy(x => x.Name).ToListAsync());

    [HttpPost("suppliers")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateSupplier(SupplierRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) return BadRequest(new { message = "نام تأمین‌کننده الزامی است." });
        var entity = new Supplier { Name = request.Name.Trim(), ContactName = request.ContactName?.Trim(), Phone = request.Phone?.Trim(), Email = request.Email?.Trim(), Address = request.Address?.Trim(), TaxNumber = request.TaxNumber?.Trim() };
        db.Suppliers.Add(entity); await db.SaveChangesAsync(); return Ok(entity);
    }

    [HttpGet("batches")]
    public async Task<IActionResult> Batches([FromQuery] int? warehouseId, [FromQuery] int? productId, [FromQuery] bool expiringOnly = false)
    {
        var q = from b in db.InventoryBatches.AsNoTracking()
                join p in db.Products.AsNoTracking() on b.ProductId equals p.Id
                join w in db.Warehouses.AsNoTracking() on b.WarehouseId equals w.Id
                select new { b.Id, b.ProductId, productName = p.Name, b.WarehouseId, warehouseName = w.Name, b.BatchNumber, b.ExpiryDate, b.Quantity, b.UnitCost, b.CreatedAtUtc };
        if (warehouseId.HasValue) q = q.Where(x => x.WarehouseId == warehouseId);
        if (productId.HasValue) q = q.Where(x => x.ProductId == productId);
        if (expiringOnly) q = q.Where(x => x.ExpiryDate != null && x.ExpiryDate <= DateOnly.FromDateTime(DateTime.UtcNow.AddDays(90)) && x.Quantity > 0);
        return Ok(await q.OrderBy(x => x.ExpiryDate).Take(500).ToListAsync());
    }

    [HttpGet("movements")]
    public async Task<IActionResult> Movements() => Ok(await (from m in db.StockMovements.AsNoTracking()
        join p in db.Products.AsNoTracking() on m.ProductId equals p.Id
        join w in db.Warehouses.AsNoTracking() on m.WarehouseId equals w.Id
        orderby m.CreatedAtUtc descending
        select new { m.Id, product = p.Name, warehouse = w.Name, m.QuantityChange, m.MovementType, m.Reference, m.Notes, m.CreatedAtUtc }).Take(300).ToListAsync());

    [HttpPost("adjust")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Adjust(StockAdjustment request)
    {
        if (request.QuantityChange == 0 || string.IsNullOrWhiteSpace(request.Reason)) return BadRequest(new { message = "مقدار تغییر و علت آن الزامی است." });
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var product = await db.Products.FindAsync(request.ProductId);
        var warehouse = await db.Warehouses.FindAsync(request.WarehouseId);
        if (product is null || warehouse is null) return NotFound(new { message = "محصول یا انبار یافت نشد." });
        var batch = request.BatchId.HasValue ? await db.InventoryBatches.FirstOrDefaultAsync(x => x.Id == request.BatchId && x.ProductId == product.Id && x.WarehouseId == warehouse.Id) : null;
        if (request.BatchId.HasValue && batch is null) return BadRequest(new { message = "سری ساخت انتخاب‌شده معتبر نیست." });
        if (batch is not null && batch.Quantity + request.QuantityChange < 0) return Conflict(new { message = "موجودی سری ساخت کافی نیست." });
        if (product.StockQuantity + request.QuantityChange < 0) return Conflict(new { message = "موجودی کل محصول منفی می‌شود." });
        product.StockQuantity += request.QuantityChange;
        if (batch is not null) batch.Quantity += request.QuantityChange;
        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        db.StockMovements.Add(new StockMovement { ProductId = product.Id, WarehouseId = warehouse.Id, BatchId = batch?.Id, QuantityChange = request.QuantityChange, MovementType = "Adjustment", Notes = request.Reason.Trim(), ActorUserId = actor });
        db.AuditEvents.Add(new AuditEvent { ActorUserId = actor, Action = "StockAdjusted", EntityType = "Product", EntityId = product.Id.ToString(), Details = $"Warehouse={warehouse.Code}; Delta={request.QuantityChange}; Reason={request.Reason.Trim()}", IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() });
        await db.SaveChangesAsync(); await tx.CommitAsync(); return Ok(new { product.Id, product.StockQuantity });
    }

    [HttpGet("purchase-orders")]
    public async Task<IActionResult> PurchaseOrders() => Ok(await db.PurchaseOrders.AsNoTracking().Include(x => x.Items).OrderByDescending(x => x.CreatedAtUtc).Take(200).ToListAsync());

    [HttpPost("purchase-orders")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreatePurchaseOrder(PurchaseCreate request)
    {
        if (request.Items is null || request.Items.Count == 0 || request.Items.Any(x => x.ProductId <= 0 || x.Quantity <= 0 || x.UnitCost < 0 || string.IsNullOrWhiteSpace(x.BatchNumber))) return BadRequest(new { message = "اقلام سفارش خرید معتبر نیستند؛ تعداد، بهای خرید و سری ساخت را بررسی کنید." });
        if (!await db.Suppliers.AnyAsync(x => x.Id == request.SupplierId && x.IsActive) || !await db.Warehouses.AnyAsync(x => x.Id == request.WarehouseId && x.IsActive)) return BadRequest(new { message = "تأمین‌کننده یا انبار معتبر نیست." });
        var ids = request.Items.Select(x => x.ProductId).Distinct().ToArray();
        if (await db.Products.CountAsync(x => ids.Contains(x.Id) && x.IsActive) != ids.Length) return BadRequest(new { message = "یک یا چند محصول معتبر نیستند." });
        var order = new PurchaseOrder { PurchaseNumber = $"PO-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(100,999)}", SupplierId = request.SupplierId, WarehouseId = request.WarehouseId, Notes = request.Notes?.Trim(), TotalAmount = request.Items.Sum(x => x.Quantity * x.UnitCost), Items = request.Items.Select(x => new PurchaseOrderLine { ProductId = x.ProductId, Quantity = x.Quantity, UnitCost = x.UnitCost, BatchNumber = x.BatchNumber.Trim(), ExpiryDate = x.ExpiryDate }).ToList() };
        db.PurchaseOrders.Add(order); await db.SaveChangesAsync(); return Ok(new { order.Id, order.PurchaseNumber, order.Status, order.TotalAmount });
    }

    [HttpPost("purchase-orders/{id:int}/receive")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ReceivePurchase(int id)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var order = await db.PurchaseOrders.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id);
        if (order is null) return NotFound();
        if (order.Status != "Draft") return Conflict(new { message = "این سفارش خرید قبلاً دریافت یا نهایی شده است." });
        foreach (var line in order.Items)
        {
            var product = await db.Products.FirstAsync(x => x.Id == line.ProductId);
            var batch = await db.InventoryBatches.FirstOrDefaultAsync(x => x.ProductId == line.ProductId && x.WarehouseId == order.WarehouseId && x.BatchNumber == line.BatchNumber);
            if (batch is null) { batch = new InventoryBatch { ProductId = line.ProductId, WarehouseId = order.WarehouseId, BatchNumber = line.BatchNumber, ExpiryDate = line.ExpiryDate, Quantity = 0, UnitCost = line.UnitCost }; db.InventoryBatches.Add(batch); }
            else if (batch.ExpiryDate != line.ExpiryDate) return Conflict(new { message = $"تاریخ انقضای سری ساخت {line.BatchNumber} با رکورد قبلی مغایرت دارد." });
            batch.Quantity += line.Quantity; product.StockQuantity += line.Quantity;
            db.FifoCostLayers.Add(new FifoCostLayer { ProductId = product.Id, WarehouseId = order.WarehouseId, BatchId = batch.Id, SourceReference = order.PurchaseNumber, OriginalQuantity = line.Quantity, RemainingQuantity = line.Quantity, UnitCost = line.UnitCost, ExpiryDate = line.ExpiryDate });
            await db.SaveChangesAsync();
            db.StockMovements.Add(new StockMovement { ProductId = product.Id, WarehouseId = order.WarehouseId, BatchId = batch.Id, QuantityChange = line.Quantity, MovementType = "PurchaseReceipt", Reference = order.PurchaseNumber, Notes = $"دریافت از سفارش خرید {order.PurchaseNumber}", ActorUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "" });
        }
        var purchaseExpense = await db.FinancialAccounts.FirstOrDefaultAsync(x => x.Code == "PURCHASE" && x.IsActive);
        var supplierPayable = await db.FinancialAccounts.FirstOrDefaultAsync(x => x.Code == "AP" && x.IsActive);
        if (purchaseExpense is not null && supplierPayable is not null && !await db.JournalEntries.AnyAsync(x => x.SourceType == "PurchaseReceipt" && x.SourceReference == order.PurchaseNumber))
        {
            var journal = new JournalEntry { EntryNumber = $"PUR-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(100,999)}", Description = $"ثبت حسابداری دریافت خرید {order.PurchaseNumber}", SourceType = "PurchaseReceipt", SourceReference = order.PurchaseNumber, CreatedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "" };
            journal.Lines.Add(new JournalLine { FinancialAccountId = purchaseExpense.Id, Debit = order.TotalAmount, Memo = "بهای خرید کالا" });
            journal.Lines.Add(new JournalLine { FinancialAccountId = supplierPayable.Id, Credit = order.TotalAmount, Memo = "بدهی به تأمین‌کننده" });
            db.JournalEntries.Add(journal);
        }
        order.Status = "Received"; order.ReceivedAtUtc = DateTime.UtcNow;
        db.AuditEvents.Add(new AuditEvent { ActorUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "", Action = "PurchaseReceived", EntityType = "PurchaseOrder", EntityId = order.Id.ToString(), Details = $"{order.PurchaseNumber}; Amount={order.TotalAmount}", IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() });
        await db.SaveChangesAsync(); await tx.CommitAsync(); return Ok(new { order.Id, order.Status, order.ReceivedAtUtc });
    }

    [HttpGet("alerts")]
    public async Task<IActionResult> Alerts()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var expiryLimit = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(90));
        var low = await db.Products.AsNoTracking().Where(x => x.IsActive && x.StockQuantity <= 5).OrderBy(x => x.StockQuantity).Select(x => new { x.Id, x.Name, x.StockQuantity }).ToListAsync();
        var expiring = await (from b in db.InventoryBatches.AsNoTracking() join p in db.Products.AsNoTracking() on b.ProductId equals p.Id where b.Quantity > 0 && b.ExpiryDate != null && b.ExpiryDate <= expiryLimit orderby b.ExpiryDate select new { b.Id, product = p.Name, b.BatchNumber, b.ExpiryDate, b.Quantity, expired = b.ExpiryDate < today }).Take(200).ToListAsync();
        return Ok(new { lowStock = low, expiring });
    }

    [HttpGet("fifo/valuation")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> FifoValuation()
    {
        var layers = await db.FifoCostLayers.AsNoTracking().Where(x => x.RemainingQuantity > 0)
            .Join(db.Products.AsNoTracking(), x => x.ProductId, p => p.Id, (x,p) => new { x.ProductId, product = p.Name, x.WarehouseId, x.BatchId, x.SourceReference, x.RemainingQuantity, x.UnitCost, value = x.RemainingQuantity * x.UnitCost, x.ExpiryDate, x.CreatedAtUtc })
            .OrderBy(x => x.product).ThenBy(x => x.CreatedAtUtc).ToListAsync();
        var uncosted = await db.SaleCostAllocations.AsNoTracking().Where(x => x.CostEstimated).SumAsync(x => (int?)x.Quantity) ?? 0;
        return Ok(new { layers, inventoryValue = layers.Sum(x => x.value), uncostedLegacySaleUnits = uncosted, note = "موجودی افتتاحیه فاقد لایه بهای خرید با بهای صفر/نامشخص علامت‌گذاری می‌شود؛ برای گزارش سود دقیق باید لایه افتتاحیه معتبر ثبت شود." });
    }

    [HttpGet("fifo/cost-of-goods")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CostOfGoods([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var start = (from ?? DateTime.UtcNow.Date.AddDays(-29)).Date;
        var end = (to ?? DateTime.UtcNow.Date).Date.AddDays(1);
        if (start >= end || (end - start).TotalDays > 366) return BadRequest(new { message = "بازه گزارش حداکثر ۳۶۶ روز باشد." });
        var allocations = await (from a in db.SaleCostAllocations.AsNoTracking()
            join o in db.Orders.AsNoTracking() on a.OrderId equals o.Id
            where o.CreatedAtUtc >= start && o.CreatedAtUtc < end && o.Status != "Cancelled"
            select new { o.OrderNumber, o.CreatedAtUtc, a.Quantity, a.UnitCost, a.CostEstimated, cost = a.Quantity * a.UnitCost }).ToListAsync();
        return Ok(new { from = start, to = end.AddDays(-1), cogs = allocations.Sum(x => x.cost), estimatedUnits = allocations.Where(x => x.CostEstimated).Sum(x => x.Quantity), rows = allocations.GroupBy(x => new { x.OrderNumber, x.CreatedAtUtc }).Select(g => new { g.Key.OrderNumber, g.Key.CreatedAtUtc, quantity = g.Sum(x => x.Quantity), cost = g.Sum(x => x.cost), estimatedUnits = g.Where(x => x.CostEstimated).Sum(x => x.Quantity) }).OrderByDescending(x => x.CreatedAtUtc) });
    }

    [HttpGet("reports/summary")]
    public async Task<IActionResult> Summary([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var start = (from ?? DateTime.UtcNow.Date.AddDays(-29)).Date;
        var end = (to ?? DateTime.UtcNow.Date).Date.AddDays(1);
        if (end <= start || (end - start).TotalDays > 366) return BadRequest(new { message = "بازه گزارش باید حداکثر ۳۶۶ روز باشد." });
        var orders = db.Orders.AsNoTracking().Where(x => x.CreatedAtUtc >= start && x.CreatedAtUtc < end && x.Status != "Cancelled");
        var purchases = db.PurchaseOrders.AsNoTracking().Where(x => x.ReceivedAtUtc >= start && x.ReceivedAtUtc < end);
        return Ok(new { from = start, to = end.AddDays(-1), orderCount = await orders.CountAsync(), sales = await orders.SumAsync(x => (decimal?)x.Total) ?? 0m, purchaseCount = await purchases.CountAsync(), purchases = await purchases.SumAsync(x => (decimal?)x.TotalAmount) ?? 0m, topProducts = await (from i in db.OrderItems.AsNoTracking() join o in orders on i.OrderId equals o.Id group i by i.ProductName into g orderby g.Sum(x => x.Quantity) descending select new { product = g.Key, quantity = g.Sum(x => x.Quantity), revenue = g.Sum(x => x.UnitPrice * x.Quantity) }).Take(10).ToListAsync() });
    }
}

public sealed record WarehouseRequest(string Name, string Code, string? Address);
public sealed record SupplierRequest(string Name, string? ContactName, string? Phone, string? Email, string? Address, string? TaxNumber);
public sealed record StockAdjustment(int ProductId, int WarehouseId, int? BatchId, int QuantityChange, string Reason);
public sealed record PurchaseLineRequest(int ProductId, int Quantity, decimal UnitCost, string BatchNumber, DateOnly? ExpiryDate);
public sealed record PurchaseCreate(int SupplierId, int WarehouseId, string? Notes, List<PurchaseLineRequest> Items);
