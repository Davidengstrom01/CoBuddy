namespace CoBuddy.Api.Models;

public class ManualExpense
{
    public int Id { get; set; }
    public int StatementId { get; set; }
    public Statement Statement { get; set; } = null!;

    public string Description { get; set; } = "";
    public decimal AmountSek { get; set; }
    public DateOnly Date { get; set; }
    public string Label { get; set; } = nameof(TransactionLabel.Common);
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
