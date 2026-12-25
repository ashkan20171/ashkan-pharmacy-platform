using System.Globalization;
using Ashkan.Pharmacy.Domain;
using Ashkan.Pharmacy.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Pharmacy.Api.Controllers;

[ApiController, Authorize(Roles = "Admin"), Route("api/admin/operations")]
public sealed class OperationsController(PharmacyDbContext db) : ControllerBase
{
    [HttpGet("tax-profiles")]
    public async Task<IActionResult> TaxProfiles() => Ok(await db.TaxProfiles.AsNoTracking().OrderByDescending(x => x.IsDefault).ToListAsync());

    [HttpPost("tax-profiles")]
    public async Task<IActionResult> SaveTaxProfile(TaxProfileRequest r)
    {
        if (string.IsNullOrWhiteSpace(r.Name) || r.Name.Length > 100 || r.RatePercent < 0 || r.RatePercent > 100)
            return BadRequest(new { message = "نام و نرخ مالیات معتبر نیست؛ نرخ باید بین صفر تا صد باشد." });
        if (r.IsDefault) foreach (var old in await db.TaxProfiles.Where(x => x.IsDefault).ToListAsync()) old.IsDefault = false;
        var item = new TaxProfile { Name = r.Name.Trim(), RatePercent = r.RatePercent, IsDefault = r.IsDefault };
        db.TaxProfiles.Add(item); await db.SaveChangesAsync(); return Ok(new { item.Id, item.Name, item.RatePercent, item.IsDefault });
    }

    [HttpPost("tax/calculate")]
    public async Task<IActionResult> CalculateTax(TaxCalculationRequest r)
    {
        if (r.NetAmount < 0 || r.NetAmount > 1_000_000_000_000m || r.TaxProfileId <= 0) return BadRequest(new { message = "مبلغ یا شناسه نرخ مالیات معتبر نیست." });
        var tax = await db.TaxProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.Id == r.TaxProfileId && x.IsActive);
        if (tax is null) return NotFound(new { message = "پروفایل مالیاتی یافت نشد." });
        var amount = decimal.Round(r.NetAmount * tax.RatePercent / 100m, 2, MidpointRounding.AwayFromZero);
        return Ok(new { netAmount = r.NetAmount, taxRate = tax.RatePercent, taxAmount = amount, grossAmount = r.NetAmount + amount, note = "محاسبه اطلاعاتی است؛ اعمال مالیات روی فاکتور فروش نیازمند تأیید تنظیمات مالیاتی و مقررات محل فعالیت است." });
    }

    [HttpGet("employees")]
    public async Task<IActionResult> Employees() => Ok(await db.Employees.AsNoTracking().OrderBy(x => x.EmployeeNumber).Select(x => new { x.Id, x.EmployeeNumber, x.FullName, x.Email, x.JobTitle, x.BaseSalary, x.IsActive }).ToListAsync());

    [HttpPost("employees")]
    public async Task<IActionResult> CreateEmployee(EmployeeRequest r)
    {
        if (string.IsNullOrWhiteSpace(r.EmployeeNumber) || r.EmployeeNumber.Length > 40 || string.IsNullOrWhiteSpace(r.FullName) || r.FullName.Length > 200 || r.BaseSalary < 0)
            return BadRequest(new { message = "شماره پرسنلی، نام و حقوق پایه معتبر الزامی است." });
        var number = r.EmployeeNumber.Trim();
        if (await db.Employees.AnyAsync(x => x.EmployeeNumber == number)) return Conflict(new { message = "شماره پرسنلی تکراری است." });
        var employee = new Employee { EmployeeNumber = number, FullName = r.FullName.Trim(), Email = r.Email?.Trim(), JobTitle = r.JobTitle?.Trim(), BaseSalary = r.BaseSalary };
        db.Employees.Add(employee); await db.SaveChangesAsync(); return CreatedAtAction(nameof(Employees), new { id = employee.Id }, new { employee.Id, employee.EmployeeNumber });
    }

    [HttpGet("payroll")]
    public async Task<IActionResult> Payroll() => Ok(await db.PayrollRuns.AsNoTracking().OrderByDescending(x => x.Period).Select(x => new { x.Id, x.Period, x.Status, x.TotalGross, x.TotalDeductions, x.TotalNet, x.PaymentDateUtc, x.JournalEntryId, employees = x.Lines.Count }).ToListAsync());

    [HttpPost("payroll")]
    public async Task<IActionResult> CreatePayroll(PayrollRequest r)
    {
        if (!DateTime.TryParseExact(r.Period + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _) || r.Lines is null || r.Lines.Count == 0 || r.Lines.Count > 500)
            return BadRequest(new { message = "دوره باید به شکل YYYY-MM و حداقل یک ردیف حقوق داشته باشد." });
        if (await db.PayrollRuns.AnyAsync(x => x.Period == r.Period)) return Conflict(new { message = "برای این دوره قبلاً لیست حقوق ثبت شده است." });
        var ids = r.Lines.Select(x => x.EmployeeId).Distinct().ToArray();
        var employees = await db.Employees.Where(x => ids.Contains(x.Id) && x.IsActive).ToDictionaryAsync(x => x.Id);
        if (employees.Count != ids.Length || ids.Length != r.Lines.Count || r.Lines.Any(x => x.GrossAmount <= 0 || x.Deductions < 0 || x.Deductions > x.GrossAmount || !employees.ContainsKey(x.EmployeeId)))
            return BadRequest(new { message = "کارمند نامعتبر یا مبلغ ناخالص/کسورات نامعتبر است." });
        var run = new PayrollRun { Period = r.Period, Status = "Draft" };
        foreach (var line in r.Lines) run.Lines.Add(new PayrollLine { EmployeeId = line.EmployeeId, GrossAmount = line.GrossAmount, Deductions = line.Deductions, NetAmount = line.GrossAmount - line.Deductions, Note = line.Note?.Trim() });
        run.TotalGross = run.Lines.Sum(x => x.GrossAmount); run.TotalDeductions = run.Lines.Sum(x => x.Deductions); run.TotalNet = run.Lines.Sum(x => x.NetAmount);
        db.PayrollRuns.Add(run); await db.SaveChangesAsync(); return Ok(new { run.Id, run.Period, run.TotalGross, run.TotalDeductions, run.TotalNet, run.Status });
    }

    [HttpPost("payroll/{id:int}/post")]
    public async Task<IActionResult> PostPayroll(int id)
    {
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var run = await db.PayrollRuns.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id);
        if (run is null) return NotFound();
        if (run.Status != "Draft") return Conflict(new { message = "فقط لیست حقوق پیش‌نویس قابل ثبت است." });
        var expense = await db.FinancialAccounts.FirstOrDefaultAsync(x => x.Code == "EXP-PAYROLL" && x.IsActive);
        var payable = await db.FinancialAccounts.FirstOrDefaultAsync(x => x.Code == "PAYROLL-PAYABLE" && x.IsActive);
        if (expense is null || payable is null) return BadRequest(new { message = "حساب هزینه حقوق یا حقوق پرداختنی در کدینگ وجود ندارد." });
        var entry = new JournalEntry { EntryNumber = $"PAY-{run.Period.Replace("-", "")}", Description = $"ثبت حقوق و دستمزد دوره {run.Period}", SourceType = "Payroll", SourceReference = run.Period, CreatedByUserId = User.Identity?.Name ?? "system" };
        if (run.TotalGross > 0) entry.Lines.Add(new JournalLine { FinancialAccountId = expense.Id, Debit = run.TotalGross, Memo = "هزینه حقوق ناخالص" });
        if (run.TotalNet > 0) entry.Lines.Add(new JournalLine { FinancialAccountId = payable.Id, Credit = run.TotalNet, Memo = "خالص حقوق پرداختنی" });
        if (run.TotalDeductions > 0) { var deductions = await db.FinancialAccounts.FirstOrDefaultAsync(x => x.Code == "PAYROLL-DEDUCTIONS" && x.IsActive); if (deductions is null) return BadRequest(new { message = "حساب کسورات حقوق تعریف نشده است." }); entry.Lines.Add(new JournalLine { FinancialAccountId = deductions.Id, Credit = run.TotalDeductions, Memo = "کسورات حقوق" }); }
        if (entry.Lines.Count < 2) return BadRequest(new { message = "مبالغ حقوق برای ثبت سند کافی نیست." });
        db.JournalEntries.Add(entry); run.Status = "Posted"; run.PaymentDateUtc = DateTime.UtcNow; await db.SaveChangesAsync(); run.JournalEntryId = entry.Id; await db.SaveChangesAsync(); await tx.CommitAsync();
        return Ok(new { run.Id, run.Status, run.JournalEntryId, entry.EntryNumber });
    }

    [HttpGet("bank-lines")]
    public async Task<IActionResult> BankLines([FromQuery] int accountId) => Ok(await db.BankStatementLines.AsNoTracking().Where(x => accountId == 0 || x.FinancialAccountId == accountId).OrderByDescending(x => x.TransactionDateUtc).Take(500).ToListAsync());

    [HttpPost("bank-lines")]
    public async Task<IActionResult> ImportBankLine(BankLineRequest r)
    {
        if (r.FinancialAccountId <= 0 || r.Amount == 0 || string.IsNullOrWhiteSpace(r.ExternalReference) || r.ExternalReference.Length > 120 || string.IsNullOrWhiteSpace(r.Description) || r.Description.Length > 500)
            return BadRequest(new { message = "حساب بانکی، مبلغ غیرصفر، شرح و شناسه یکتای تراکنش الزامی است." });
        var account = await db.FinancialAccounts.FirstOrDefaultAsync(x => x.Id == r.FinancialAccountId && x.IsActive && x.AccountType == "Asset");
        if (account is null) return BadRequest(new { message = "حساب دارایی/بانکی معتبر نیست." });
        if (await db.BankStatementLines.AnyAsync(x => x.FinancialAccountId == r.FinancialAccountId && x.ExternalReference == r.ExternalReference.Trim())) return Conflict(new { message = "این تراکنش قبلاً وارد شده است." });
        var line = new BankStatementLine { FinancialAccountId = r.FinancialAccountId, TransactionDateUtc = r.TransactionDateUtc, Amount = r.Amount, Description = r.Description.Trim(), ExternalReference = r.ExternalReference.Trim() };
        db.BankStatementLines.Add(line); await db.SaveChangesAsync(); return Ok(new { line.Id, message = "تراکنش بانکی وارد شد؛ برای تطبیق باید سند حسابداری مرتبط انتخاب شود." });
    }

    [HttpPost("bank-lines/{id:int}/reconcile")]
    public async Task<IActionResult> Reconcile(int id, ReconcileRequest r)
    {
        var line = await db.BankStatementLines.FirstOrDefaultAsync(x => x.Id == id);
        if (line is null) return NotFound(); if (line.IsReconciled) return Conflict(new { message = "این تراکنش قبلاً تطبیق شده است." });
        var entry = await db.JournalEntries.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == r.JournalEntryId);
        if (entry is null) return NotFound(new { message = "سند حسابداری یافت نشد." });
        var accountMovement = entry.Lines.Where(x => x.FinancialAccountId == line.FinancialAccountId).Sum(x => x.Debit - x.Credit);
        if (accountMovement != line.Amount) return BadRequest(new { message = "مبلغ یا جهت گردش حساب در سند با صورت‌حساب بانکی مطابقت ندارد.", statementAmount = line.Amount, journalMovement = accountMovement });
        line.IsReconciled = true; line.JournalEntryId = entry.Id; line.ReconciledAtUtc = DateTime.UtcNow; await db.SaveChangesAsync();
        return Ok(new { line.Id, line.IsReconciled, line.JournalEntryId, message = "تطبیق بانکی با موفقیت ثبت شد." });
    }

    [HttpGet("report-data")]
    public async Task<IActionResult> ReportData([FromQuery] string report = "profit-loss", [FromQuery] DateTime? from = null, [FromQuery] DateTime? to = null)
    {
        var start = (from ?? DateTime.UtcNow.Date.AddDays(-30)).Date; var end = (to ?? DateTime.UtcNow.Date).Date.AddDays(1);
        if (start >= end || (end - start).TotalDays > 366) return BadRequest(new { message = "بازه گزارش حداکثر ۳۶۶ روز باشد." });
        var lines = await (from l in db.JournalLines.AsNoTracking() join j in db.JournalEntries.AsNoTracking() on l.JournalEntryId equals j.Id join a in db.FinancialAccounts.AsNoTracking() on l.FinancialAccountId equals a.Id where j.EntryDateUtc >= start && j.EntryDateUtc < end select new { j.EntryNumber, j.EntryDateUtc, j.Description, a.Code, Account = a.Name, a.AccountType, l.Debit, l.Credit }).ToListAsync();
        if (report == "profit-loss") return Ok(new { report, from = start, to = end.AddDays(-1), rows = lines.Where(x => x.AccountType is "Income" or "Expense"), totals = new { income = lines.Where(x => x.AccountType == "Income").Sum(x => x.Credit - x.Debit), expenses = lines.Where(x => x.AccountType == "Expense").Sum(x => x.Debit - x.Credit) } });
        if (report == "journal") return Ok(new { report, from = start, to = end.AddDays(-1), rows = lines });
        return BadRequest(new { message = "گزارش پشتیبانی‌شده: profit-loss یا journal." });
    }
}

public sealed record TaxProfileRequest(string Name, decimal RatePercent, bool IsDefault);
public sealed record TaxCalculationRequest(int TaxProfileId, decimal NetAmount);
public sealed record EmployeeRequest(string EmployeeNumber, string FullName, string? Email, string? JobTitle, decimal BaseSalary);
public sealed record PayrollLineRequest(int EmployeeId, decimal GrossAmount, decimal Deductions, string? Note);
public sealed record PayrollRequest(string Period, List<PayrollLineRequest> Lines);
public sealed record BankLineRequest(int FinancialAccountId, DateTime TransactionDateUtc, string Description, string ExternalReference, decimal Amount);
public sealed record ReconcileRequest(int JournalEntryId);
