namespace Ashkan.Pharmacy.Domain;

public sealed class FinancialAccount : BaseEntity
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string AccountType { get; set; } = "Asset";
    public bool IsSystem { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class JournalEntry : BaseEntity
{
    public string EntryNumber { get; set; } = "";
    public DateTime EntryDateUtc { get; set; } = DateTime.UtcNow;
    public string Description { get; set; } = "";
    public string SourceType { get; set; } = "Manual";
    public string? SourceReference { get; set; }
    public string CreatedByUserId { get; set; } = "";
    public ICollection<JournalLine> Lines { get; set; } = new List<JournalLine>();
}

public sealed class JournalLine : BaseEntity
{
    public int JournalEntryId { get; set; }
    public int FinancialAccountId { get; set; }
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    public string? Memo { get; set; }
}
