using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features;

var builder = WebApplication.CreateBuilder(args);

// Retries are off because moving cards uses explicit transactions.
builder.AddNpgsqlDbContext<AppDbContext>("taskboard", settings => settings.DisableRetry = true);

builder.Services
    .AddIdentityCore<AppUser>(options => options.User.RequireUniqueEmail = true)
    .AddEntityFrameworkStores<AppDbContext>()
    .AddSignInManager();

builder.Services
    .AddAuthentication(IdentityConstants.ApplicationScheme)
    .AddIdentityCookies(cookies => cookies.ApplicationCookie!.Configure(options =>
    {
        options.Cookie.Name = "taskboard";
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;

        // This is an API: answer with a status code instead of redirecting to a login page.
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    }));

builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddProblemDetails();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();

    if (app.Environment.IsDevelopment())
    {
        await Seeder.SeedAsync(
            db,
            scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>(),
            DateOnly.FromDateTime(DateTime.Now));
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseExceptionHandler();
}

app.UseAuthentication();
app.UseAuthorization();

// The application files are public; they hold no data. Everything under /api needs a signed-in
// user, except signing in itself.
app.MapStaticAssets().AllowAnonymous();

var api = app.MapGroup("/api").AddEndpointFilter<CsrfFilter>();
api.MapAuthEndpoints();
api.MapBoardEndpoints();
api.MapListEndpoints();
api.MapCardEndpoints();
api.MapFallback(() => Results.NotFound());

app.MapFallbackToFile("index.html").AllowAnonymous();

app.Run();

public partial class Program;
