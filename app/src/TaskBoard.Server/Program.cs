using TaskBoard.Server.Api;
using TaskBoard.Server.Auth;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Contracts;

var builder = WebApplication.CreateBuilder(args);

// Retries are off so that endpoints can use ordinary transactions.
builder.AddNpgsqlDbContext<AppDbContext>("taskboard", settings => settings.DisableRetry = true);
builder.AddCookieSignIn();
builder.Services.AddProblemDetails();
builder.Services.AddSignalR();
// A request with a missing field, or null where the contract has none, is a 400 before any endpoint sees it.
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.RespectNullableAnnotations = true;
    options.SerializerOptions.RespectRequiredConstructorParameters = true;
});

var app = builder.Build();
await app.PrepareDatabaseAsync();

app.MapStaticAssets();
app.UseAuthentication();
app.UseAuthorization();
app.UseApiProtection();
app.MapApi();
app.MapHub<LiveHub>(LiveUpdatesContract.Path);
if (app.Environment.IsDevelopment())
    app.MapHealthChecks("/health");
app.MapFallbackToFile("index.html");
app.Run();

public partial class Program;
