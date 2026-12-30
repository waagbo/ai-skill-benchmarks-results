using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Server.Endpoints;
using TaskBoard.Shared;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
// Retries are off because the endpoints manage their own transactions.
builder.AddNpgsqlDbContext<AppDbContext>("taskboard", settings => settings.DisableRetry = true);

builder.Services.AddIdentity<AppUser, IdentityRole<Guid>>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Lockout.MaxFailedAccessAttempts = 10;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(1);
    })
    .AddEntityFrameworkStores<AppDbContext>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "TaskBoard.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    // An API answers with status codes; the client decides where to go.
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
});
builder.Services.AddAuthorization();
builder.Services.AddProblemDetails();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    if (app.Environment.IsDevelopment())
    {
        await Seeder.SeedAsync(db, scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>());
    }
}

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();

var api = app.MapGroup("/api").RequireAuthorization();
api.AddEndpointFilter(async (context, next) =>
{
    var request = context.HttpContext.Request;
    return HttpMethods.IsGet(request.Method) || request.Headers.ContainsKey(Api.CsrfHeader)
        ? await next(context)
        : Results.StatusCode(StatusCodes.Status400BadRequest);
});
api.MapAuth();
api.MapBoards();
api.MapLists();
api.MapCards();
api.MapMembers();
// Unknown API paths must not fall through to the client's index.html.
app.Map("/api/{**path}", () => Results.NotFound());

app.MapDefaultEndpoints();
app.MapStaticAssets();
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program;
