using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Server.Auth;
using TaskBoard.Server.Boards;
using TaskBoard.Server.Cards;
using TaskBoard.Server.Data;
using TaskBoard.Server.Lists;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Retries are off because the endpoints run their own transactions.
builder.AddNpgsqlDbContext<AppDbContext>("taskboard", settings => settings.DisableRetry = true);

builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
builder.Services.AddAuthorization();
builder.Services
    .AddIdentityCore<AppUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Lockout.MaxFailedAccessAttempts = 10;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddSignInManager();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "TaskBoard.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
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

builder.Services.ConfigureHttpJsonOptions(options =>
{
    // A missing or null value in a request is a bad request, not a null deep inside a handler.
    options.SerializerOptions.RespectNullableAnnotations = true;
    options.SerializerOptions.RespectRequiredConstructorParameters = true;
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();

    if (app.Environment.IsDevelopment())
    {
        await DevelopmentSeeder.SeedAsync(
            db,
            scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>(),
            scope.ServiceProvider.GetRequiredService<TimeProvider>());
    }
}

app.Use((context, next) =>
{
    var headers = context.Response.Headers;
    headers.XContentTypeOptions = "nosniff";
    headers.XFrameOptions = "DENY";
    headers["Referrer-Policy"] = "no-referrer";

    var request = context.Request;
    var changes = !HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method);
    if (changes && request.Path.StartsWithSegments("/api") && !request.Headers.ContainsKey(ApiHeaders.Csrf))
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return Task.CompletedTask;
    }

    return next(context);
});

app.UseAuthentication();
app.UseAuthorization();

var api = app.MapGroup("/api").RequireAuthorization();
api.MapAuth();
api.MapBoards();

var board = api.MapGroup("/boards/{boardId:guid}").RequireBoardMember();
board.MapBoard();
board.MapMembers();
board.MapLabels();
board.MapLists();
board.MapCards();

// An unknown API address is an error, not the web page.
api.Map("/{**path}", () => Results.NotFound());

// The files of the web client are public: the sign-in page is part of them.
app.MapStaticAssets();
app.MapFallbackToFile("index.html");

app.Run();

/// <summary>Visible to the tests, which start the server in memory.</summary>
public partial class Program;
