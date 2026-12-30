using Microsoft.AspNetCore.Identity;
using TaskBoard.Web.Data;
using TaskBoard.Web.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Retries are off because writes use explicit transactions (see BoardEndpoints).
builder.AddNpgsqlDbContext<AppDbContext>("taskboard", settings => settings.DisableRetry = true);

builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
builder.Services.AddAuthorization();
builder.Services
    .AddIdentityCore<AppUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Lockout.MaxFailedAccessAttempts = 10;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddSignInManager();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "TaskBoard.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.ExpireTimeSpan = TimeSpan.FromHours(12);
    options.SlidingExpiration = true;
    options.Events.OnRedirectToLogin = context => SetStatus(context.Response, StatusCodes.Status401Unauthorized);
    options.Events.OnRedirectToAccessDenied = context => SetStatus(context.Response, StatusCodes.Status403Forbidden);

    static Task SetStatus(HttpResponse response, int status)
    {
        response.StatusCode = status;
        return Task.CompletedTask;
    }
});

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.RespectNullableAnnotations = true;
    options.SerializerOptions.RespectRequiredConstructorParameters = true;
});
builder.Services.AddProblemDetails();

// In Development a body that cannot be read would otherwise surface as an exception, and so as a 500.
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);

var app = builder.Build();

app.UseExceptionHandler();
app.UseApiProtection();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

var api = app.MapGroup("/api").RequireAuthorization();
api.MapAuthEndpoints();
api.MapBoardEndpoints();
api.MapFallback(() => Results.NotFound());

app.MapFallbackToFile("index.html");

// Runs before the server starts listening, so a request never meets a half-prepared database.
await app.Services.InitialiseDatabaseAsync(seed: app.Environment.IsDevelopment());

await app.RunAsync();

/// <summary>Lets the integration tests start the application.</summary>
public partial class Program;
