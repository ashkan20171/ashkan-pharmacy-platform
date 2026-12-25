using System.Security.Claims;
using Ashkan.Pharmacy.Domain;
using Ashkan.Pharmacy.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Pharmacy.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/finance")]
public sealed class FinanceController(PharmacyDbContext db) : ControllerBase
{
    [HttpGet("accounts")]
    public async Task<IActionResult> Accounts()
    {
        var accounts = await db.FinancialAccounts.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Code).ToListAsync();
        var balances = await db.JournalLines.AsNoTracking().GroupBy(x => x.FinancialAccountId)
            .Select(g => new { AccountId = g.Key, Debit = g.Sum(x => x.Debit), Credit = g.Sum(x => x.Credit) }).ToDictionaryAsync(x => x.AccountId);
        return Ok(accounts.Select(a => new { a.Id, a.Code, a.Name, a.AccountType, balance = Balance(a.AccountType, balances.GetValueOrDefault(a.Id)?.Debit ?? 0m, balances.GetValueOrDefault(a.Id)?.Credit ?? 0m) }));
    }

    [HttpGet("entries")]
    public async Task<IActionResult> Entries([FromQuery] int take = 100) => Ok(await db.JournalEntries.AsNoTracking()
        .OrderByDescending(x => x.EntryDateUtc).Take(Math.Clamp(take, 1, 250))
        .Select(x => new { x.Id, x.EntryNumber, x.EntryDateUtc, x.Description, x.SourceType, x.SourceReference,
            debit = x.Lines.Sum(l => l.Debit), credit = x.Lines.Sum(l => l.Credit),
            lines = x.Lines.Select(l => new { l.FinancialAccountId, account = db.FinancialAccounts.Where(a => a.Id == l.FinancialAccountId).Select(a => a.Name).FirstOrDefault(), l.Debit, l.Credit, l.Memo }) })
        .ToListAsync());

    [HttpGet("summary")]
    public async Task<IActionResult> Summary([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var start = (from ?? DateTime.UtcNow.Date.AddDays(-30)).Date;
        var end = (to ?? DateTime.UtcNow.Date).Date.AddDays(1);
        if (start >= end || (end - start).TotalDays > 366) return BadRequest(new { message = "بازه گزارش باید معتبر و حداکثر ۳۶۶ روز باشد." });
        var lines = await (from line in db.JournalLines.AsNoTracking()
                           join entry in db.JournalEntries.AsNoTracking() on line.JournalEntryId equals entry.Id
                           join account in db.FinancialAccounts.AsNoTracking() on line.FinancialAccountId equals account.Id
                           where entry.EntryDateUtc >= start && entry.EntryDateUtc < end
                           select new { account.AccountType, line.Debit, line.Credit }).ToListAsync();
        var income = lines.Where(x => x.AccountType == "Income").Sum(x => x.Credit - x.Debit);
        var expenses = lines.Where(x => x.AccountType == "Expense").Sum(x => x.Debit - x.Credit);
        var assets = lines.Where(x => x.AccountType == "Asset").Sum(x => x.Debit - x.Credit);
        var liabilities = lines.Where(x => x.AccountType == "Liability").Sum(x => x.Credit - x.Debit);
        var equity = lines.Where(x => x.AccountType == "Equity").Sum(x => x.Credit - x.Debit);
        return Ok(new { from = start, to = end.AddDays(-1), income, expenses, netProfit = income - expenses, assets, liabilities, equity, entryCount = await db.JournalEntries.CountAsync(x => x.EntryDateUtc >= start && x.EntryDateUtc < end) });
    }

    [HttpPost("accounts")]
    public async Task<IActionResult> CreateAccount(AccountRequest request)
    {
        var code = request.Code?.Trim(); var name = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(code) || code.Length > 30 || string.IsNullOrWhiteSpace(name) || name.Length > 160 || request.AccountType is not ("Asset" or "Liability" or "Equity" or "Income" or "Expense"))
            return BadRequest(new { message = "کد، نام یا نوع حساب معتبر نیست." });
        if (await db.FinancialAccounts.AnyAsync(x => x.Code == code)) return Conflict(new { message = "کد حساب تکراری است." });
        var account = new FinancialAccount { Code = code, Name = name, AccountType = request.AccountType };
        db.FinancialAccounts.Add(account); await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Accounts), new { id = account.Id }, new { account.Id, account.Code, account.Name });
    }

    [HttpPost("entries")]
    public async Task<IActionResult> CreateEntry(JournalRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Description) || request.Description.Length > 500 || request.Lines is null || request.Lines.Count < 2 || request.Lines.Count > 30)
            return BadRequest(new { message = "شرح سند و حداقل دو ردیف الزامی است." });
        if (request.Lines.Any(x => x.Amount <= 0 || (x.Side != "Debit" && x.Side != "Credit")))
            return BadRequest(new { message = "هر ردیف باید مبلغ مثبت و ماهیت بدهکار یا بستانکار داشته باشد." });
        var debit = request.Lines.Where(x => x.Side == "Debit").Sum(x => x.Amount);
        var credit = request.Lines.Where(x => x.Side == "Credit").Sum(x => x.Amount);
        if (debit != credit) return BadRequest(new { message = "سند تراز نیست؛ جمع بدهکار و بستانکار باید برابر باشد." });
        var ids = request.Lines.Select(x => x.AccountId).Distinct().ToArray();
        if (await db.FinancialAccounts.CountAsync(x => ids.Contains(x.Id) && x.IsActive) != ids.Length) return BadRequest(new { message = "یک یا چند حساب وجود ندارد یا غیرفعال است." });
        var entry = new JournalEntry { EntryNumber = $"JV-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(100,999)}", Description = request.Description.Trim(), SourceType = "Manual", CreatedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "", EntryDateUtc = DateTime.UtcNow };
        foreach (var line in request.Lines) entry.Lines.Add(new JournalLine { FinancialAccountId = line.AccountId, Debit = line.Side == "Debit" ? line.Amount : 0, Credit = line.Side == "Credit" ? line.Amount : 0, Memo = line.Memo?.Trim() });
        db.JournalEntries.Add(entry); await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Entries), new { id = entry.Id }, new { entry.Id, entry.EntryNumber });
    }

    [HttpPost("expenses")]
    public async Task<IActionResult> RecordExpense(ExpenseRequest request)
    {
        if (request.Amount <= 0 || string.IsNullOrWhiteSpace(request.Description) || request.Description.Length > 500 || request.PaymentAccountId <= 0)
            return BadRequest(new { message = "مبلغ، شرح و حساب پرداخت معتبر الزامی است." });
        var cash = await db.FinancialAccounts.FirstOrDefaultAsync(x => x.Id == request.PaymentAccountId && x.IsActive && x.AccountType == "Asset");
        var expense = await db.FinancialAccounts.FirstOrDefaultAsync(x => x.Code == "EXP-GENERAL" && x.IsActive);
        if (cash is null || expense is null) return BadRequest(new { message = "حساب پرداخت یا حساب هزینه عمومی یافت نشد." });
        var entry = new JournalEntry { EntryNumber = $"EX-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(100,999)}", Description = request.Description.Trim(), SourceType = "Expense", CreatedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "" };
        entry.Lines.Add(new JournalLine { FinancialAccountId = expense.Id, Debit = request.Amount, Memo = "ثبت هزینه" });
        entry.Lines.Add(new JournalLine { FinancialAccountId = cash.Id, Credit = request.Amount, Memo = "پرداخت از صندوق/بانک" });
        db.JournalEntries.Add(entry); await db.SaveChangesAsync();
        return Ok(new { entry.Id, entry.EntryNumber, message = "هزینه با سند دوطرفه ثبت شد." });
    }

    [HttpPost("settlements")]
    public async Task<IActionResult> Settle(SettlementRequest request)
    {
        if (request.Amount <= 0 || request.PaymentAccountId <= 0 || request.Type is not ("SupplierPayment" or "CustomerReceipt") || string.IsNullOrWhiteSpace(request.Description) || request.Description.Length > 500)
            return BadRequest(new { message = "نوع تسویه، مبلغ، حساب و شرح معتبر الزامی است." });
        var cash = await db.FinancialAccounts.FirstOrDefaultAsync(x => x.Id == request.PaymentAccountId && x.IsActive && x.AccountType == "Asset");
        var counterCode = request.Type == "SupplierPayment" ? "AP" : "AR";
        var counter = await db.FinancialAccounts.FirstOrDefaultAsync(x => x.Code == counterCode && x.IsActive);
        if (cash is null || counter is null) return BadRequest(new { message = "حساب صندوق/بانک یا حساب طرف مقابل یافت نشد." });
        var entry = new JournalEntry { EntryNumber = $"SET-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(100,999)}", Description = request.Description.Trim(), SourceType = request.Type, SourceReference = request.Reference?.Trim(), CreatedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "" };
        if (request.Type == "SupplierPayment")
        {
            entry.Lines.Add(new JournalLine { FinancialAccountId = counter.Id, Debit = request.Amount, Memo = "تسویه بدهی تأمین‌کننده" });
            entry.Lines.Add(new JournalLine { FinancialAccountId = cash.Id, Credit = request.Amount, Memo = "پرداخت از صندوق/بانک" });
        }
        else
        {
            entry.Lines.Add(new JournalLine { FinancialAccountId = cash.Id, Debit = request.Amount, Memo = "دریافت از مشتری" });
            entry.Lines.Add(new JournalLine { FinancialAccountId = counter.Id, Credit = request.Amount, Memo = "تسویه مطالبات مشتری" });
        }
        db.JournalEntries.Add(entry); await db.SaveChangesAsync();
        return Ok(new { entry.Id, entry.EntryNumber, message = "تسویه در دفتر روزنامه ثبت شد." });
    }

    private static decimal Balance(string type, decimal debit, decimal credit) => type is "Asset" or "Expense" ? debit - credit : credit - debit;
}

public sealed record AccountRequest(string Code, string Name, string AccountType);
public sealed record JournalRequest(string Description, List<JournalLineRequest> Lines);
public sealed record JournalLineRequest(int AccountId, string Side, decimal Amount, string? Memo);
public sealed record ExpenseRequest(decimal Amount, int PaymentAccountId, string Description);

public sealed record SettlementRequest(string Type, decimal Amount, int PaymentAccountId, string Description, string? Reference);
