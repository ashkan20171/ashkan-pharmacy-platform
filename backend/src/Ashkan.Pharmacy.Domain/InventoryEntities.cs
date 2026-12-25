namespace Ashkan.Pharmacy.Domain;

public sealed class Warehouse : BaseEntity
{
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public string? Address { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class Supplier : BaseEntity
{
    public string Name { get; set; } = "";
    public string? ContactName { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? TaxNumber { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class InventoryBatch : BaseEntity
{
    public int ProductId { get; set; }
    public int WarehouseId { get; set; }
    public string BatchNumber { get; set; } = "";
    public DateOnly? ExpiryDate { get; set; }
    public int Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public string? Notes { get; set; }
}

public sealed class StockMovement : BaseEntity
{
    public int ProductId { get; set; }
    public int WarehouseId { get; set; }
    public int? BatchId { get; set; }
    public int QuantityChange { get; set; }
    public string MovementType { get; set; } = "Adjustment";
    public string? Reference { get; set; }
    public string? Notes { get; set; }
    public string ActorUserId { get; set; } = "";
}

public sealed class PurchaseOrder : BaseEntity
{
    public string PurchaseNumber { get; set; } = "";
    public int SupplierId { get; set; }
    public int WarehouseId { get; set; }
    public string Status { get; set; } = "Draft";
    public decimal TotalAmount { get; set; }
    public string? Notes { get; set; }
    public DateTime? ReceivedAtUtc { get; set; }
    public ICollection<PurchaseOrderLine> Items { get; set; } = new List<PurchaseOrderLine>();
}

public sealed class PurchaseOrderLine : BaseEntity
{
    public int PurchaseOrderId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public string BatchNumber { get; set; } = "";
    public DateOnly? ExpiryDate { get; set; }
}
