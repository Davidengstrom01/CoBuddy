using CoBuddy.Api.DTOs;
using CoBuddy.Api.Services;

namespace CoBuddy.Api.Endpoints;

public static class ManualExpenseEndpoints
{
    public static void MapManualExpenseEndpoints(this WebApplication app)
    {
        app.MapPut("/api/manual-expenses/{id:int}", async (int id, UpdateManualExpenseRequest req, StatementService svc) =>
        {
            var result = await svc.UpdateManualExpenseAsync(id, req);
            return result is null ? Results.NotFound() : Results.Ok(result);
        });

        app.MapDelete("/api/manual-expenses/{id:int}", async (int id, StatementService svc) =>
        {
            var deleted = await svc.DeleteManualExpenseAsync(id);
            return deleted ? Results.NoContent() : Results.NotFound();
        });
    }
}
