using TaskBoard.Web.Data;
using TaskBoard.Web.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddDatabase();
builder.Services.AddSecurity();
builder.Services.AddFeatures();

var app = builder.Build();

app.UseSecurityHeaders();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgeryOnStateChanges();

// The client's own files are all that is reachable without a session, besides signing in.
app.MapStaticAssets().AllowAnonymous();
app.MapFeatures();
app.MapFallbackToFile("index.html").AllowAnonymous();

await app.PrepareDatabaseAsync();
await app.RunAsync();

public partial class Program;
