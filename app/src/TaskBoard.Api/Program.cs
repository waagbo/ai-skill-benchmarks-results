using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Api.Data;
using TaskBoard.Api.Endpoints;
using TaskBoard.Shared;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
// Retries are off because board changes run in explicit transactions.
builder.AddNpgsqlDbContext<BoardDbContext>("taskboard", settings => settings.DisableRetry = true);

builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
builder.Services.AddAuthorization();
builder.Services.AddScoped<BoardAccess>();
builder.Services.AddIdentityCore<User>(o => o.User.RequireUniqueEmail = true)
    .AddEntityFrameworkStores<BoardDbContext>()
    .AddSignInManager();
builder.Services.ConfigureApplicationCookie(o =>
{
    o.Cookie.Name = "TaskBoard.Auth";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.Events.OnRedirectToLogin = c => { c.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
    o.Events.OnRedirectToAccessDenied = c => { c.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BoardDbContext>();
    await db.Database.MigrateAsync();
    if (app.Environment.IsDevelopment())
        await DevelopmentSeed.RunAsync(db, scope.ServiceProvider.GetRequiredService<UserManager<User>>());
}

app.UseAuthentication();
app.UseAuthorization();

var api = app.MapGroup("/api").RequireAuthorization().AddEndpointFilter(async (context, next) =>
{
    var request = context.HttpContext.Request;
    return !HttpMethods.IsGet(request.Method) && !request.Headers.ContainsKey(Csrf.Header)
        ? Results.BadRequest()
        : await next(context);
});
api.MapAuthEndpoints();
api.MapBoardEndpoints();
api.MapListEndpoints();
api.MapCardEndpoints();
api.Map("/{**rest}", () => Results.NotFound());

// The client's files are public: they contain the sign-in page and no data.
app.MapStaticAssets();
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program;
