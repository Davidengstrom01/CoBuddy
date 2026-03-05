using CoBuddy.Api.Services;

namespace CoBuddy.Api.Endpoints;

public static class StatementEndpoints
{
    public static void MapStatementEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/statements");

        group.MapPost("/upload", async (IFormFile file, StatementService svc) =>
        {
            if (file == null || file.ContentType != "application/pdf")
                return Results.BadRequest("Please upload a PDF file.");
            var result = await svc.UploadStatementAsync(file);
            return Results.Created($"/api/statements/{result.Id}", result);
        }).DisableAntiforgery();

        group.MapGet("/", async (StatementService svc) =>
            Results.Ok(await svc.GetAllAsync()));

        group.MapGet("/{id:int}", async (int id, StatementService svc) =>
        {
            var s = await svc.GetByIdAsync(id);
            return s is null ? Results.NotFound() : Results.Ok(s);
        });

        group.MapDelete("/{id:int}", async (int id, StatementService svc) =>
        {
            var deleted = await svc.DeleteAsync(id);
            return deleted ? Results.NoContent() : Results.NotFound();
        });

        group.MapGet("/{id:int}/transactions", async (int id, string? label, StatementService svc) =>
            Results.Ok(await svc.GetTransactionsAsync(id, label)));

        group.MapGet("/{id:int}/manual-expenses", async (int id, StatementService svc) =>
            Results.Ok(await svc.GetManualExpensesAsync(id)));

        group.MapPost("/{id:int}/manual-expenses", async (int id, CoBuddy.Api.DTOs.CreateManualExpenseRequest req, StatementService svc) =>
        {
            var result = await svc.AddManualExpenseAsync(id, req);
            return Results.Created($"/api/manual-expenses/{result.Id}", result);
        });

        group.MapGet("/{id:int}/summary", async (int id, StatementService svc) =>
            Results.Ok(await svc.GetSummaryAsync(id)));

        group.MapPatch("/{id:int}/payer", async (int id, CoBuddy.Api.DTOs.UpdateBillPayerRequest req, StatementService svc) =>
        {
            var result = await svc.UpdateBillPayerAsync(id, req.BillPayer);
            return result is null ? Results.NotFound() : Results.Ok(result);
        });
    }
}
