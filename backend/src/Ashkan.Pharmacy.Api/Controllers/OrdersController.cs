using System.Security.Claims;
using Ashkan.Pharmacy.Application;
using Ashkan.Pharmacy.Domain;
using Ashkan.Pharmacy.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Pharmacy.Api.Controllers;

[ApiController, Authorize, Route("api/orders")]
public sealed class OrdersController(PharmacyDbContext db) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpPost]
    public async Task<IActionResult> Create(CheckoutRequest request)
    {
        if (request.Items is null || request.Items.Count == 0 || request.Items.Count > 50 ||
            request.Items.Any(x => x.ProductId <= 0 || x.Quantity < 1 || x.Quantity > 50))
            return BadRequest(new { message = "اقلام سفارش معتبر نیستند." });

        if (!string.Equals(request.PaymentMethod, "CashOnDelivery", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "روش پرداخت انتخاب‌شده هنوز فعال نیست. در حال حاضر پرداخت هنگام تحویل در دسترس است." });

        string recipient, phone, address;
        if (request.AddressId.HasValue)
        {
            var saved = await db.CustomerAddresses.FirstOrDefaultAsync(x => x.Id == request.AddressId && x.UserId == UserId);
            if (saved is null) return BadRequest(new { message = "نشانی انتخاب‌شده معتبر نیست." });
            recipient = saved.RecipientName;
            phone = saved.PhoneNumber;
            address = $"{saved.Country}، {saved.Province}، {saved.City}، {saved.AddressLine}، کدپستی: {saved.PostalCode}";
        }
        else
        {
            recipient = request.RecipientName?.Trim() ?? "";
            phone = request.PhoneNumber?.Trim() ?? "";
            address = request.ShippingAddress?.Trim() ?? "";
            if (recipient.Length is 0 or > 120 || phone.Length is 0 or > 30 || address.Length is 0 or > 1000)
                return BadRequest(new { message = "اطلاعات گیرنده و نشانی الزامی یا بیش از حد مجاز است." });
        }

        var quantities = request.Items.GroupBy(x => x.ProductId).ToDictionary(x => x.Key, x => x.Sum(y => y.Quantity));
        if (quantities.Values.Any(x => x > 50)) return BadRequest(new { message = "حداکثر تعداد هر محصول در سفارش ۵۰ عدد است." });
        var ids = quantities.Keys.ToArray();
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var products = await db.Products.Where(p => ids.Contains(p.Id) && p.IsActive).ToDictionaryAsync(p => p.Id);
        if (products.Count != ids.Length) return BadRequest(new { message = "یک یا چند محصول در دسترس نیست." });

        foreach (var pair in quantities)
        {
            var product = products[pair.Key];
            if (product.RequiresPrescription)
                return Conflict(new { message = $"محصول «{product.Name}» نیازمند بررسی نسخه است؛ تا تأیید داروساز امکان خرید آن وجود ندارد." });
            if (product.StockQuantity < pair.Value)
                return Conflict(new { message = $"موجودی محصول «{product.Name}» کافی نیست." });
        }

        var subtotal = quantities.Sum(x => products[x.Key].Price * x.Value);
        decimal discount = 0;
        Coupon? coupon = null;
        if (!string.IsNullOrWhiteSpace(request.CouponCode))
        {
            coupon = await db.Coupons.FirstOrDefaultAsync(x => x.Code == request.CouponCode.Trim().ToUpper() && x.IsActive);
            var now = DateTime.UtcNow;
            if (coupon is null || (coupon.StartsAtUtc.HasValue && coupon.StartsAtUtc > now) ||
                (coupon.ExpiresAtUtc.HasValue && coupon.ExpiresAtUtc < now) ||
                (coupon.UsageLimit.HasValue && coupon.UsageCount >= coupon.UsageLimit) ||
                subtotal < coupon.MinimumOrderAmount)
                return BadRequest(new { message = "کد تخفیف معتبر نیست یا شرایط استفاده از آن فراهم نیست." });
            discount = coupon.DiscountType == "Fixed" ? coupon.DiscountValue : subtotal * coupon.DiscountValue / 100m;
            if (coupon.MaximumDiscount.HasValue) discount = Math.Min(discount, coupon.MaximumDiscount.Value);
            discount = Math.Clamp(discount, 0m, subtotal);
            coupon.UsageCount++;
        }

        var order = new Order
        {
            UserId = UserId,
            OrderNumber = $"ASH-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}"[..20],
            RecipientName = recipient, PhoneNumber = phone, ShippingAddress = address,
            Subtotal = subtotal, DiscountAmount = discount, CouponCode = coupon?.Code,
            ShippingAmount = 0, Total = subtotal - discount,
            PaymentMethod = "CashOnDelivery", Status = "Processing"
        };
        foreach (var pair in quantities)
        {
            var product = products[pair.Key];
            product.StockQuantity -= pair.Value;
            order.Items.Add(new OrderItem { ProductId = product.Id, ProductName = product.Name, UnitPrice = product.Price, Quantity = pair.Value });
        }
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        foreach (var item in order.Items)
        {
            var remaining = item.Quantity;
            var layers = await db.FifoCostLayers.Where(x => x.ProductId == item.ProductId && x.RemainingQuantity > 0)
                .OrderBy(x => x.CreatedAtUtc).ThenBy(x => x.Id).ToListAsync();
            foreach (var layer in layers)
            {
                if (remaining == 0) break;
                var taken = Math.Min(remaining, layer.RemainingQuantity);
                layer.RemainingQuantity -= taken;
                if (layer.BatchId.HasValue)
                {
                    var batch = await db.InventoryBatches.FirstOrDefaultAsync(x => x.Id == layer.BatchId.Value);
                    if (batch is not null) batch.Quantity = Math.Max(0, batch.Quantity - taken);
                }
                db.SaleCostAllocations.Add(new SaleCostAllocation { OrderId = order.Id, OrderItemId = item.Id, ProductId = item.ProductId, CostLayerId = layer.Id, Quantity = taken, UnitCost = layer.UnitCost, CostEstimated = false });
                db.StockMovements.Add(new StockMovement { ProductId = item.ProductId, WarehouseId = layer.WarehouseId, BatchId = layer.BatchId, QuantityChange = -taken, MovementType = "SaleFIFO", Reference = order.OrderNumber, Notes = $"مصرف FIFO برای سفارش {order.OrderNumber}", ActorUserId = UserId });
                remaining -= taken;
            }
            // Legacy opening stock may pre-date FIFO layers. Preserve checkout availability,
            // but explicitly mark its cost as estimated/unknown instead of inventing a cost.
            if (remaining > 0)
            {
                db.SaleCostAllocations.Add(new SaleCostAllocation { OrderId = order.Id, OrderItemId = item.Id, ProductId = item.ProductId, Quantity = remaining, UnitCost = 0m, CostEstimated = true });
                var mainWarehouse = await db.Warehouses.FirstOrDefaultAsync(x => x.Code == "MAIN");
                if (mainWarehouse is not null)
                    db.StockMovements.Add(new StockMovement { ProductId = item.ProductId, WarehouseId = mainWarehouse.Id, QuantityChange = -remaining, MovementType = "SaleLegacyUncosted", Reference = order.OrderNumber, Notes = "مصرف موجودی افتتاحیه فاقد لایه بهای FIFO", ActorUserId = UserId });
            }
        }
        db.PaymentTransactions.Add(new PaymentTransaction { OrderId = order.Id, Provider = "CashOnDelivery", Status = "PayableOnDelivery", Amount = order.Total });
        db.CustomerNotifications.Add(new CustomerNotification
        {
            UserId = UserId, Title = "سفارش ثبت شد", Message = $"سفارش {order.OrderNumber} با موفقیت ثبت شد.",
            Type = "Order", RelatedOrderId = order.Id
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return CreatedAtAction(nameof(Detail), new { id = order.Id },
            new OrderDto(order.Id, order.OrderNumber, order.Subtotal, order.ShippingAmount, order.Total, order.Status, order.CreatedAtUtc));
    }

    [HttpGet("mine")]
    public async Task<IActionResult> Mine() =>
        Ok(await db.Orders.AsNoTracking().Where(o => o.UserId == UserId).OrderByDescending(o => o.CreatedAtUtc)
            .Select(o => new { o.Id, o.OrderNumber, o.Subtotal, o.DiscountAmount, o.CouponCode, o.ShippingAmount, o.Total, o.Status, o.PaymentMethod, o.CreatedAtUtc })
            .ToListAsync());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Detail(int id)
    {
        var order = await db.Orders.AsNoTracking().Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == UserId);
        if (order is null) return NotFound();
        return Ok(new
        {
            order.Id, order.OrderNumber, order.Subtotal, order.DiscountAmount, order.CouponCode,
            order.ShippingAmount, order.Total, order.Status, order.PaymentMethod,
            order.RecipientName, order.PhoneNumber, order.ShippingAddress, order.CreatedAtUtc,
            items = order.Items.Select(x => new { x.Id, x.ProductId, x.ProductName, x.Quantity, x.UnitPrice })
        });
    }
}
