using System.Security.Claims;
using Ashkan.Pharmacy.Application;
using Ashkan.Pharmacy.Domain;
using Ashkan.Pharmacy.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Pharmacy.Api.Controllers;

[ApiController, Authorize, Route("api/customer")]
public sealed class CustomerController(UserManager<ApplicationUser> users, PharmacyDbContext db) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("profile")]
    public async Task<IActionResult> Profile()
    {
        var user = await users.FindByIdAsync(UserId);
        return user is null ? NotFound() : Ok(new { user.Id, user.FullName, user.Email, user.PhoneNumber });
    }

    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile(UpdateProfileRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length > 120)
            return BadRequest(new { message = "نام و نام خانوادگی معتبر نیست." });
        var user = await users.FindByIdAsync(UserId);
        if (user is null) return NotFound();
        user.FullName = request.FullName.Trim();
        user.PhoneNumber = request.PhoneNumber?.Trim();
        var result = await users.UpdateAsync(user);
        return result.Succeeded ? Ok(new { user.FullName, user.Email, user.PhoneNumber }) : BadRequest(new { errors = result.Errors.Select(x => x.Description) });
    }

    [HttpGet("addresses")]
    public async Task<IActionResult> Addresses() =>
        Ok(await db.CustomerAddresses.AsNoTracking().Where(x => x.UserId == UserId).OrderByDescending(x => x.IsDefault).ThenByDescending(x => x.CreatedAtUtc).ToListAsync());

    [HttpPost("addresses")]
    public async Task<IActionResult> AddAddress(AddressRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.RecipientName) || string.IsNullOrWhiteSpace(request.PhoneNumber) ||
            string.IsNullOrWhiteSpace(request.City) || string.IsNullOrWhiteSpace(request.AddressLine))
            return BadRequest(new { message = "نام گیرنده، تلفن، شهر و نشانی الزامی است." });
        if (request.Title.Length > 100 || request.RecipientName.Length > 120 || request.PhoneNumber.Length > 30 ||
            request.Country.Length > 100 || request.Province.Length > 100 || request.City.Length > 100 ||
            request.PostalCode.Length > 30 || request.AddressLine.Length > 1000)
            return BadRequest(new { message = "یکی از فیلدهای نشانی بیش از طول مجاز است." });
        if (request.IsDefault)
            foreach (var old in await db.CustomerAddresses.Where(x => x.UserId == UserId && x.IsDefault).ToListAsync()) old.IsDefault = false;
        var item = new CustomerAddress { UserId = UserId, Title = request.Title.Trim(), RecipientName = request.RecipientName.Trim(),
            PhoneNumber = request.PhoneNumber.Trim(), Country = request.Country.Trim(), Province = request.Province.Trim(),
            City = request.City.Trim(), PostalCode = request.PostalCode.Trim(), AddressLine = request.AddressLine.Trim(), IsDefault = request.IsDefault };
        db.CustomerAddresses.Add(item);
        await db.SaveChangesAsync();
        return Ok(new { item.Id, message = "نشانی ذخیره شد." });
    }

    [HttpDelete("addresses/{id:int}")]
    public async Task<IActionResult> DeleteAddress(int id)
    {
        var item = await db.CustomerAddresses.FirstOrDefaultAsync(x => x.Id == id && x.UserId == UserId);
        if (item is null) return NotFound();
        db.CustomerAddresses.Remove(item);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("notifications")]
    public async Task<IActionResult> Notifications() =>
        Ok(await db.CustomerNotifications.AsNoTracking().Where(x => x.UserId == UserId).OrderByDescending(x => x.CreatedAtUtc).Take(100).ToListAsync());

    [HttpPatch("notifications/{id:int}/read")]
    public async Task<IActionResult> MarkRead(int id)
    {
        var item = await db.CustomerNotifications.FirstOrDefaultAsync(x => x.Id == id && x.UserId == UserId);
        if (item is null) return NotFound();
        item.IsRead = true;
        await db.SaveChangesAsync();
        return NoContent();
    }
}

[ApiController, Authorize, Route("api/wishlist")]
public sealed class WishlistController(PharmacyDbContext db) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> List() =>
        Ok(await db.WishlistItems.AsNoTracking().Where(x => x.UserId == UserId)
            .Include(x => x.Product).Where(x => x.Product != null && x.Product.IsActive)
            .Select(x => new { x.Id, product = new { x.Product!.Id, x.Product.Name, x.Product.Slug, x.Product.Price, x.Product.ImageUrl, x.Product.StockQuantity } }).ToListAsync());

    [HttpPost("{productId:int}")]
    public async Task<IActionResult> Add(int productId)
    {
        if (!await db.Products.AnyAsync(x => x.Id == productId && x.IsActive)) return NotFound();
        if (await db.WishlistItems.AnyAsync(x => x.UserId == UserId && x.ProductId == productId)) return Conflict(new { message = "این محصول قبلاً به علاقه‌مندی‌ها اضافه شده است." });
        db.WishlistItems.Add(new WishlistItem { UserId = UserId, ProductId = productId });
        await db.SaveChangesAsync();
        return Ok(new { message = "به علاقه‌مندی‌ها اضافه شد." });
    }

    [HttpDelete("{productId:int}")]
    public async Task<IActionResult> Remove(int productId)
    {
        var item = await db.WishlistItems.FirstOrDefaultAsync(x => x.UserId == UserId && x.ProductId == productId);
        if (item is null) return NotFound();
        db.WishlistItems.Remove(item);
        await db.SaveChangesAsync();
        return NoContent();
    }
}

[ApiController, Authorize, Route("api/coupons")]
public sealed class CouponsController(PharmacyDbContext db) : ControllerBase
{
    [HttpPost("validate")]
    public async Task<IActionResult> Validate(CouponCheckRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Code) || request.Subtotal < 0) return BadRequest();
        var code = request.Code.Trim().ToUpperInvariant();
        var coupon = await db.Coupons.AsNoTracking().FirstOrDefaultAsync(x => x.Code == code && x.IsActive);
        var now = DateTime.UtcNow;
        if (coupon is null || (coupon.StartsAtUtc.HasValue && coupon.StartsAtUtc > now) ||
            (coupon.ExpiresAtUtc.HasValue && coupon.ExpiresAtUtc < now) ||
            (coupon.UsageLimit.HasValue && coupon.UsageCount >= coupon.UsageLimit) ||
            request.Subtotal < coupon.MinimumOrderAmount)
            return BadRequest(new { message = "کد تخفیف معتبر نیست یا شرایط استفاده از آن فراهم نیست." });
        var discount = coupon.DiscountType == "Fixed"
            ? coupon.DiscountValue
            : request.Subtotal * coupon.DiscountValue / 100m;
        if (coupon.MaximumDiscount.HasValue) discount = Math.Min(discount, coupon.MaximumDiscount.Value);
        discount = Math.Clamp(discount, 0m, request.Subtotal);
        return Ok(new CouponResult(coupon.Code, coupon.DiscountType, coupon.DiscountValue, discount, request.Subtotal - discount));
    }
}

[ApiController, Authorize, Route("api/payments")]
public sealed class PaymentsController(PharmacyDbContext db) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("methods")]
    [AllowAnonymous]
    public IActionResult Methods() => Ok(new[] {
        new { code = "CashOnDelivery", title = "پرداخت هنگام تحویل", enabled = true },
        new { code = "Online", title = "پرداخت آنلاین", enabled = false, note = "اتصال درگاه بانکی پس از انتخاب ارائه‌دهنده و دریافت کلیدهای پذیرنده فعال می‌شود." }
    });

    [HttpGet("mine")]
    public async Task<IActionResult> Mine() =>
        Ok(await db.PaymentTransactions.AsNoTracking().Include(x => x.Order)
            .Where(x => x.Order != null && x.Order.UserId == UserId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new { x.Id, x.OrderId, orderNumber = x.Order!.OrderNumber, x.Provider, x.Status, x.Amount, x.ProviderReference, x.CreatedAtUtc })
            .ToListAsync());
}
