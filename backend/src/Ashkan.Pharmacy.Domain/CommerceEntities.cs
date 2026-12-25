namespace Ashkan.Pharmacy.Domain;

public sealed class CustomerAddress : BaseEntity
{
    public string UserId { get; set; } = "";
    public string Title { get; set; } = "";
    public string RecipientName { get; set; } = "";
    public string PhoneNumber { get; set; } = "";
    public string Country { get; set; } = "ایران";
    public string Province { get; set; } = "";
    public string City { get; set; } = "";
    public string PostalCode { get; set; } = "";
    public string AddressLine { get; set; } = "";
    public bool IsDefault { get; set; }
}

public sealed class Coupon : BaseEntity
{
    public string Code { get; set; } = "";
    public string DiscountType { get; set; } = "Percent";
    public decimal DiscountValue { get; set; }
    public decimal? MaximumDiscount { get; set; }
    public decimal MinimumOrderAmount { get; set; }
    public int? UsageLimit { get; set; }
    public int UsageCount { get; set; }
    public DateTime? StartsAtUtc { get; set; }
    public DateTime? ExpiresAtUtc { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class WishlistItem : BaseEntity
{
    public string UserId { get; set; } = "";
    public int ProductId { get; set; }
    public Product? Product { get; set; }
}

public sealed class CustomerNotification : BaseEntity
{
    public string UserId { get; set; } = "";
    public string Title { get; set; } = "";
    public string Message { get; set; } = "";
    public string Type { get; set; } = "Info";
    public bool IsRead { get; set; }
    public int? RelatedOrderId { get; set; }
}

public sealed class PaymentTransaction : BaseEntity
{
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    public string Provider { get; set; } = "CashOnDelivery";
    public string Status { get; set; } = "Pending";
    public decimal Amount { get; set; }
    public string? ProviderReference { get; set; }
}
