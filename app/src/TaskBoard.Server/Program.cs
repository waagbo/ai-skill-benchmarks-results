using TaskBoard.Server.Boards;
using TaskBoard.Server.Data;
using TaskBoard.Server.Security;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddNpgsqlDbContext<AppDbContext>("taskboard");
builder.AddSecurity();
builder.Services.AddProblemDetails();

// A card with a full description and checklist is well under this.
builder.WebHost.ConfigureKestrel(kestrel => kestrel.Limits.MaxRequestBodySize = 512 * 1024);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    // Outside Development, apply the migrations as a separate step before the application starts.
    await DevelopmentSeeder.MigrateAndSeedAsync(app.Services);
}
else
{
    app.UseExceptionHandler();
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseSecurityHeaders();
app.UseCsrfProtection();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapDefaultEndpoints();
// The files of the Blazor application hold no data. The sign-in page needs them.
app.MapStaticAssets().AllowAnonymous();

var api = app.MapGroup("/api");
api.MapAuthEndpoints();
api.MapBoardEndpoints();
api.Map("/{**path}", () => Results.NotFound());

app.MapFallbackToFile("index.html").AllowAnonymous();

app.Run();

/// <summary>Named so the integration tests can start the application.</summary>
public partial class Program;
