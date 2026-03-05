using CoBuddy.Api.Data;
using CoBuddy.Api.DTOs;
using CoBuddy.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CoBuddy.Api.Services;

public class StatementService(AppDbContext db, PdfParserService parser)
{
    public async Task<StatementDto> UploadStatementAsync(IFormFile file)
    {
        using var stream = file.OpenReadStream();
        var (transactions, primary, secondary) = parser.ParsePdf(stream);

        var statement = new Statement
        {
            FileName = file.FileName,
            PrimaryCardHolder = primary,
            SecondaryCardHolder = secondary,
            UploadedAt = DateTime.UtcNow
        };

        db.Statements.Add(statement);
        await db.SaveChangesAsync();

        foreach (var tx in transactions)
            tx.StatementId = statement.Id;

        db.Transactions.AddRange(transactions);
        await db.SaveChangesAsync();

        return ToDto(statement);
    }

    public async Task<List<StatementDto>> GetAllAsync() =>
        await db.Statements
            .OrderByDescending(s => s.UploadedAt)
            .Select(s => ToDto(s))
            .ToListAsync();

    public async Task<StatementDto?> GetByIdAsync(int id) =>
        await db.Statements.Where(s => s.Id == id).Select(s => ToDto(s)).FirstOrDefaultAsync();

    public async Task<bool> DeleteAsync(int id)
    {
        var statement = await db.Statements.FindAsync(id);
        if (statement == null) return false;
        db.Statements.Remove(statement);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<List<TransactionDto>> GetTransactionsAsync(int statementId, string? labelFilter)
    {
        var query = db.Transactions.Where(t => t.StatementId == statementId);
        if (!string.IsNullOrEmpty(labelFilter))
            query = query.Where(t => t.Label == labelFilter);
        return await query.OrderBy(t => t.TransactionDate).Select(t => ToTxDto(t)).ToListAsync();
    }

    public async Task<TransactionDto?> UpdateLabelAsync(int txId, string label)
    {
        var tx = await db.Transactions.FindAsync(txId);
        if (tx == null) return null;
        tx.Label = label;
        await db.SaveChangesAsync();
        return ToTxDto(tx);
    }

    public async Task<List<ManualExpenseDto>> GetManualExpensesAsync(int statementId) =>
        await db.ManualExpenses
            .Where(m => m.StatementId == statementId)
            .OrderByDescending(m => m.CreatedAt)
            .Select(m => ToManualDto(m))
            .ToListAsync();

    public async Task<ManualExpenseDto> AddManualExpenseAsync(int statementId, CreateManualExpenseRequest req)
    {
        var expense = new ManualExpense
        {
            StatementId = statementId,
            Description = req.Description,
            AmountSek = req.AmountSek,
            Date = DateOnly.Parse(req.Date),
            Label = req.Label,
            CreatedAt = DateTime.UtcNow
        };
        db.ManualExpenses.Add(expense);
        await db.SaveChangesAsync();
        return ToManualDto(expense);
    }

    public async Task<ManualExpenseDto?> UpdateManualExpenseAsync(int id, UpdateManualExpenseRequest req)
    {
        var expense = await db.ManualExpenses.FindAsync(id);
        if (expense == null) return null;
        expense.Description = req.Description;
        expense.AmountSek = req.AmountSek;
        expense.Date = DateOnly.Parse(req.Date);
        expense.Label = req.Label;
        await db.SaveChangesAsync();
        return ToManualDto(expense);
    }

    public async Task<bool> DeleteManualExpenseAsync(int id)
    {
        var expense = await db.ManualExpenses.FindAsync(id);
        if (expense == null) return false;
        db.ManualExpenses.Remove(expense);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<SummaryDto> GetSummaryAsync(int statementId)
    {
        var statement = await db.Statements.FindAsync(statementId);
        var transactions = await db.Transactions.Where(t => t.StatementId == statementId).ToListAsync();
        var manualExpenses = await db.ManualExpenses.Where(m => m.StatementId == statementId).ToListAsync();

        var davidOwn = transactions.Where(t => t.Label == "David").Sum(t => t.AmountSek);
        var feliciaOwn = transactions.Where(t => t.Label == "Felicia").Sum(t => t.AmountSek);
        var commonTotal = transactions.Where(t => t.Label == "Common").Sum(t => t.AmountSek);

        var davidManualOwn = manualExpenses.Where(m => m.Label == "David").Sum(m => m.AmountSek);
        var feliciaManualOwn = manualExpenses.Where(m => m.Label == "Felicia").Sum(m => m.AmountSek);
        var commonManualTotal = manualExpenses.Where(m => m.Label == "Common").Sum(m => m.AmountSek);

        var davidSummary = new PersonSummaryDto(
            "David",
            davidOwn,
            commonTotal / 2,
            davidManualOwn,
            commonManualTotal / 2,
            davidOwn + commonTotal / 2 + davidManualOwn + commonManualTotal / 2);

        var feliciaSummary = new PersonSummaryDto(
            "Felicia",
            feliciaOwn,
            commonTotal / 2,
            feliciaManualOwn,
            commonManualTotal / 2,
            feliciaOwn + commonTotal / 2 + feliciaManualOwn + commonManualTotal / 2);

        string owesMessage;
        if (statement?.BillPayer == "Felicia")
            owesMessage = $"David owes Felicia {davidSummary.GrandTotal:N2} kr";
        else if (statement?.BillPayer == "David")
            owesMessage = $"Felicia owes David {feliciaSummary.GrandTotal:N2} kr";
        else
        {
            var diff = davidSummary.GrandTotal - feliciaSummary.GrandTotal;
            owesMessage = diff > 0
                ? $"David owes Felicia {diff:N2} kr"
                : diff < 0
                    ? $"Felicia owes David {Math.Abs(diff):N2} kr"
                    : "All even!";
        }

        return new SummaryDto(davidSummary, feliciaSummary, owesMessage, statement?.BillPayer);
    }

    public async Task<StatementDto?> UpdateBillPayerAsync(int id, string? payer)
    {
        var statement = await db.Statements.FindAsync(id);
        if (statement == null) return null;
        statement.BillPayer = payer;
        await db.SaveChangesAsync();
        return ToDto(statement);
    }

    private static StatementDto ToDto(Statement s) => new(
        s.Id, s.FileName,
        s.StatementDate?.ToString("yyyy-MM-dd"),
        s.PrimaryCardHolder, s.SecondaryCardHolder, s.UploadedAt, s.BillPayer);

    private static TransactionDto ToTxDto(Transaction t) => new(
        t.Id, t.StatementId,
        t.TransactionDate.ToString("yyyy-MM-dd"),
        t.ProcessDate.ToString("yyyy-MM-dd"),
        t.Description, t.AmountSek,
        t.ForeignCurrency, t.ForeignAmount, t.ExchangeRate,
        t.CardHolderSection, t.Label);

    private static ManualExpenseDto ToManualDto(ManualExpense m) => new(
        m.Id, m.StatementId, m.Description, m.AmountSek,
        m.Date.ToString("yyyy-MM-dd"), m.Label, m.CreatedAt);
}
