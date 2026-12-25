namespace Ashkan.Pharmacy.Domain;

public sealed class TaxProfile : BaseEntity
{
    public string Name { get; set; } = "VAT";
    public decimal RatePercent { get; set; }
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class Employee : BaseEntity
{
    public string EmployeeNumber { get; set; } = "";
    public string FullName { get; set; } = "";
    public string? Email { get; set; }
    public string? JobTitle { get; set; }
    public decimal BaseSalary { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class PayrollRun : BaseEntity
{
    public string Period { get; set; } = ""; // YYYY-MM
    public DateTime PaymentDateUtc { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = "Draft";
    public decimal TotalGross { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal TotalNet { get; set; }
    public int? JournalEntryId { get; set; }
    public ICollection<PayrollLine> Lines { get; set; } = new List<PayrollLine>();
}

public sealed class PayrollLine : BaseEntity
{
    public int PayrollRunId { get; set; }
    public int EmployeeId { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal Deductions { get; set; }
    public decimal NetAmount { get; set; }
    public string? Note { get; set; }
}

public sealed class BankStatementLine : BaseEntity
{
    public int FinancialAccountId { get; set; }
    public DateTime TransactionDateUtc { get; set; }
    public string Description { get; set; } = "";
    public string ExternalReference { get; set; } = "";
    public decimal Amount { get; set; } // positive = credit, negative = debit
    public bool IsReconciled { get; set; }
    public int? JournalEntryId { get; set; }
    public DateTime? ReconciledAtUtc { get; set; }
}
