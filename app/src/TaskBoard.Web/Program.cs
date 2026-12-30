using TaskBoard.Web;
using TaskBoard.Web.Auth;
using TaskBoard.Web.Boards;
using TaskBoard.Web.Data;
using TaskBoard.Web.Security;

var builder = WebApplication.CreateBuilder(args);

// Retries are off: a change runs in its own transaction, and a failed one is reported, not repeated.
builder.AddNpgsqlDbContext<AppDbContext>("taskboard", settings => settings.DisableRetry = true);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ExceptionHandling>();
builder.WebHost.ConfigureKestrel(kestrel => kestrel.AddServerHeader = false);
builder.AddTaskBoardAuth();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await DatabaseSetup.MigrateAndSeedAsync(app.Services, app.Lifetime.ApplicationStopping);
}

app.UseSecurityHeaders();
app.UseExceptionHandler();
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseAuthorization();

var api = app.MapGroup("/api").AddEndpointFilter<AntiforgeryFilter>();
api.MapAuthEndpoints();
api.MapBoardEndpoints();
api.MapListEndpoints();
api.MapCardEndpoints();
api.MapCommentEndpoints();
api.MapLabelEndpoints();
api.MapMemberEndpoints();

// So that an unknown API path is not answered with the page.
api.Map("/{**rest}", () => Results.NotFound());

app.MapStaticAssets().AllowAnonymous();
app.MapFallbackToFile("index.html").AllowAnonymous();

app.Run();
