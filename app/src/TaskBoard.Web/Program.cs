using Microsoft.Extensions.DependencyInjection.Extensions;
using TaskBoard.Web;
using TaskBoard.Web.Auth;
using TaskBoard.Web.Data;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
// Retries are off: several operations run their own transaction, which a retrying strategy refuses.
builder.AddNpgsqlDbContext<BoardDbContext>("taskboard", settings => settings.DisableRetry = true);
builder.Services.TryAddSingleton(TimeProvider.System);
builder.Services.AddProblemDetails();
builder.Services.AddBoardAuth();

var app = builder.Build();

await app.PrepareDatabaseAsync();

app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultEndpoints();
app.MapStaticAssets();
app.MapApi();
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program;
