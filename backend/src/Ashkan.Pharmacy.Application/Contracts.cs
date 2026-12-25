namespace Ashkan.Pharmacy.Application;
public sealed record RegisterRequest(string Email, string Password, string FullName, string PhoneNumber);
public sealed record LoginRequest(string Email, string Password);
public sealed record AuthResponse(string AccessToken, DateTime ExpiresAtUtc, string Email, string FullName, string[] Roles);
public sealed record ProductDto(int Id, string Name, string Slug, string Description, string Brand, string? ImageUrl, decimal Price, decimal? CompareAtPrice, int StockQuantity, bool RequiresPrescription, int CategoryId, string CategoryName);
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
public sealed record CreateOrderRequest(string RecipientName, string PhoneNumber, string ShippingAddress, List<CreateOrderItemRequest> Items);
public sealed record CreateOrderItemRequest(int ProductId, int Quantity);
public sealed record OrderDto(int Id, string OrderNumber, decimal Subtotal, decimal ShippingAmount, decimal Total, string Status, DateTime CreatedAtUtc);
public sealed record CreateProductRequest(string Name, string Slug, string Description, string Brand, string? ImageUrl, decimal Price, decimal? CompareAtPrice, int StockQuantity, bool RequiresPrescription, int CategoryId);

public sealed record UpdateProfileRequest(string FullName, string? PhoneNumber);
public sealed record AddressRequest(string Title, string RecipientName, string PhoneNumber, string Country, string Province, string City, string PostalCode, string AddressLine, bool IsDefault);
public sealed record CheckoutRequest(int? AddressId, string? RecipientName, string? PhoneNumber, string? ShippingAddress, List<CreateOrderItemRequest> Items, string? CouponCode, string PaymentMethod = "CashOnDelivery");
public sealed record CouponCheckRequest(string Code, decimal Subtotal);
public sealed record CouponResult(string Code, string DiscountType, decimal DiscountValue, decimal DiscountAmount, decimal FinalSubtotal);
