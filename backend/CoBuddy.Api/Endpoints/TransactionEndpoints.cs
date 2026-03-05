using CoBuddy.Api.DTOs;
using CoBuddy.Api.Services;

namespace CoBuddy.Api.Endpoints;

public static class TransactionEndpoints
{
    public static void MapTransactionEndpoints(this WebApplication app)
    {
        app.MapPatch("/api/transactions/{id:int}/label", async (int id, UpdateLabelRequest req, StatementService svc) =>
        {
            var result = await svc.UpdateLabelAsync(id, req.Label);
            return result is null ? Results.NotFound() : Results.Ok(result);
        });
    }
}
