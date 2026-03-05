namespace CoBuddy.Api.Models;

public class Statement
{
    public int Id { get; set; }
    public string FileName { get; set; } = "";
    public DateOnly? StatementDate { get; set; }
    public string PrimaryCardHolder { get; set; } = "";
    public string SecondaryCardHolder { get; set; } = "";
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    public string? BillPayer { get; set; }  // "David" | "Felicia" | null

    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    public ICollection<ManualExpense> ManualExpenses { get; set; } = new List<ManualExpense>();
}
