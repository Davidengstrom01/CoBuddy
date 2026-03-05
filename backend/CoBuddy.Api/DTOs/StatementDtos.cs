namespace CoBuddy.Api.DTOs;

public record StatementDto(
    int Id,
    string FileName,
    string? StatementDate,
    string PrimaryCardHolder,
    string SecondaryCardHolder,
    DateTime UploadedAt,
    string? BillPayer);

public record UpdateBillPayerRequest(string? BillPayer);

public record TransactionDto(
    int Id,
    int StatementId,
    string TransactionDate,
    string ProcessDate,
    string Description,
    decimal AmountSek,
    string? ForeignCurrency,
    decimal? ForeignAmount,
    decimal? ExchangeRate,
    string CardHolderSection,
    string Label);

public record UpdateLabelRequest(string Label);

public record ManualExpenseDto(
    int Id,
    int StatementId,
    string Description,
    decimal AmountSek,
    string Date,
    string Label,
    DateTime CreatedAt);

public record CreateManualExpenseRequest(
    string Description,
    decimal AmountSek,
    string Date,
    string Label);

public record UpdateManualExpenseRequest(
    string Description,
    decimal AmountSek,
    string Date,
    string Label);

public record PersonSummaryDto(
    string Name,
    decimal OwnTransactions,
    decimal CommonShare,
    decimal ManualOwn,
    decimal ManualCommonShare,
    decimal GrandTotal);

public record SummaryDto(
    PersonSummaryDto David,
    PersonSummaryDto Felicia,
    string OwesMessage,
    string? BillPayer);
