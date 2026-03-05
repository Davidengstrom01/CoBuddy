using CoBuddy.Api.Data;
using CoBuddy.Api.Endpoints;
using CoBuddy.Api.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlite("Data Source=cobuddy.db"));

builder.Services.AddScoped<PdfParserService>();
builder.Services.AddScoped<StatementService>();
builder.Services.AddScoped<CoBuddy.Api.Services.PdfDebugService>();

builder.Services.AddCors(opt =>
    opt.AddDefaultPolicy(p =>
        p.WithOrigins("http://localhost:5173")
         .AllowAnyHeader()
         .AllowAnyMethod()));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

app.UseCors();

app.MapStatementEndpoints();
app.MapTransactionEndpoints();
app.MapManualExpenseEndpoints();

// Debug: dump raw PDF lines
app.MapPost("/api/debug/parse", async (IFormFile file, CoBuddy.Api.Services.PdfDebugService dbg) =>
{
    using var stream = file.OpenReadStream();
    var result = dbg.DumpLines(stream);
    return Results.Text(result);
}).DisableAntiforgery();

// Debug: trace parser
app.MapPost("/api/debug/trace", async (IFormFile file, CoBuddy.Api.Services.PdfParserService parser) =>
{
    parser.Debug = true;
    var old = Console.Out;
    var sb = new System.Text.StringBuilder();
    Console.SetOut(new System.IO.StringWriter(sb));
    using var stream = file.OpenReadStream();
    var (txs, primary, secondary) = parser.ParsePdf(stream);
    Console.SetOut(old);
    sb.AppendLine($"\nTotal: {txs.Count} transactions");
    sb.AppendLine($"Primary: {primary}, Secondary: {secondary}");
    return Results.Text(sb.ToString());
}).DisableAntiforgery();

app.Run();
