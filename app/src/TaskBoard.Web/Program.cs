using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Api;
using TaskBoard.Web.Data;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
// Retries are off because the board mutations use explicit transactions.
builder.AddNpgsqlDbContext<BoardDbContext>("taskboarddb", settings => settings.DisableRetry = true);

builder.Services.AddIdentityCore<AppUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Lockout.MaxFailedAccessAttempts = 10;
    })
    .AddEntityFrameworkStores<BoardDbContext>()
    .AddSignInManager();
builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "TaskBoard.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    // Development runs on plain http://localhost. Anywhere else the session cookie requires HTTPS.
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    options.Events.OnRedirectToLogin = c => { c.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
    options.Events.OnRedirectToAccessDenied = c => { c.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };
});
builder.Services.AddAuthorization();
// Keys live in the database so that sessions survive a restart.
builder.Services.AddDataProtection().SetApplicationName("TaskBoard").PersistKeysToDbContext<BoardDbContext>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BoardDbContext>();
    await db.Database.MigrateAsync();
    if (app.Environment.IsDevelopment())
        await Seeder.SeedAsync(db, scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>());
}

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.Use((context, next) =>
{
    var headers = context.Response.Headers;
    headers.XContentTypeOptions = "nosniff";
    // No other site may show the application in a frame and trick a user into clicking in it.
    headers.ContentSecurityPolicy = "frame-ancestors 'none'";
    headers["Referrer-Policy"] = "same-origin";
    return next(context);
});

app.UseAuthentication();
app.UseAuthorization();

// The client application itself is public (it contains the sign-in page); all data is behind /api.
app.MapStaticAssets();
app.MapBoardApi();
app.MapFallbackToFile("index.html");

app.Run();
