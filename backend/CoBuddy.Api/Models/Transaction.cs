namespace CoBuddy.Api.Models;

public enum TransactionLabel { David, Felicia, Common }

public class Transaction
{
    public int Id { get; set; }
    public int StatementId { get; set; }
    public Statement Statement { get; set; } = null!;

    public DateOnly TransactionDate { get; set; }
    public DateOnly ProcessDate { get; set; }
    public string Description { get; set; } = "";
    public decimal AmountSek { get; set; }

    public string? ForeignCurrency { get; set; }
    public decimal? ForeignAmount { get; set; }
    public decimal? ExchangeRate { get; set; }

    public string CardHolderSection { get; set; } = "";
    public string Label { get; set; } = nameof(TransactionLabel.Common);
}
