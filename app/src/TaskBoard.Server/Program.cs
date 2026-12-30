using TaskBoard.Server.Data;
using TaskBoard.Server.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddDatabase();
builder.Services.AddSecurity();
builder.Services.AddAntiforgeryProtection();
builder.Services.AddFeatures();

var app = builder.Build();

app.UseSecurityHeaders();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgeryProtection();

app.MapStaticAssets().AllowAnonymous();
app.MapFeatures();
// Unknown API paths must not answer with the web client.
app.Map("/api/{**rest}", () => Results.NotFound());
app.MapFallbackToFile(Security.SignInPath, "index.html").AllowAnonymous();
app.MapFallbackToFile("index.html");

await app.PrepareDatabaseAsync();

app.Run();
