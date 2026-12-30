using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Api;
using TaskBoard.Api.Data;
using TaskBoard.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

// Changes run in explicit transactions, which the retrying strategy does not allow.
builder.AddNpgsqlDbContext<AppDbContext>("taskboard", settings => settings.DisableRetry = true);

builder.Services.AddProblemDetails();

builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
builder.Services.AddIdentityCore<AppUser>(options => options.User.RequireUniqueEmail = true)
    .AddEntityFrameworkStores<AppDbContext>()
    .AddSignInManager();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "taskboard";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.SlidingExpiration = true;
    // An API answers with a status code, not with a redirect to a page.
    options.Events.OnRedirectToLogin = context => { context.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
    options.Events.OnRedirectToAccessDenied = context => { context.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };
});

// Every endpoint needs a signed-in user unless it says otherwise.
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    if (app.Environment.IsDevelopment())
    {
        await SeedData.SeedAsync(db, scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>());
    }
}

app.UseExceptionHandler();
app.UseSecurity();
app.UseAuthentication();
app.UseAuthorization();

app.MapAuth();
app.MapBoards();

// The client's files hold no data and include the sign-in page, so anyone may load them.
app.MapStaticAssets().AllowAnonymous();
app.Map("/api/{**rest}", () => Results.NotFound());
app.MapFallbackToFile("index.html").AllowAnonymous();

app.Run();

public partial class Program;
