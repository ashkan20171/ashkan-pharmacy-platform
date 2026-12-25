namespace Ashkan.Pharmacy.Domain;

/// <summary>Remaining quantity and acquisition cost for a FIFO inventory layer.</summary>
public sealed class FifoCostLayer : BaseEntity
{
    public int ProductId { get; set; }
    public int WarehouseId { get; set; }
    public int? BatchId { get; set; }
    public string SourceReference { get; set; } = "";
    public int OriginalQuantity { get; set; }
    public int RemainingQuantity { get; set; }
    public decimal UnitCost { get; set; }
    public DateOnly? ExpiryDate { get; set; }
}

public sealed class SaleCostAllocation : BaseEntity
{
    public int OrderId { get; set; }
    public int OrderItemId { get; set; }
    public int ProductId { get; set; }
    public int? CostLayerId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public bool CostEstimated { get; set; }
}

public sealed class SalesReturn : BaseEntity
{
    public string ReturnNumber { get; set; } = "";
    public int OrderId { get; set; }
    public string UserId { get; set; } = "";
    public string Status { get; set; } = "Requested";
    public string Reason { get; set; } = "";
    public decimal RefundAmount { get; set; }
    public DateTime? ProcessedAtUtc { get; set; }
    public string? ProcessedByUserId { get; set; }
    public ICollection<SalesReturnLine> Lines { get; set; } = new List<SalesReturnLine>();
}

public sealed class SalesReturnLine : BaseEntity
{
    public SalesReturn? SalesReturn { get; set; }
    public int SalesReturnId { get; set; }
    public int OrderItemId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitRefund { get; set; }
}

public sealed class AuditEvent : BaseEntity
{
    public string ActorUserId { get; set; } = "";
    public string Action { get; set; } = "";
    public string EntityType { get; set; } = "";
    public string EntityId { get; set; } = "";
    public string? Details { get; set; }
    public string? IpAddress { get; set; }
}
