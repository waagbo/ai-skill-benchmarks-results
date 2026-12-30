using System.Data.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskBoard.Server.Api;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

var builder = WebApplication.CreateBuilder(args);

// Retries are off because every change runs in one explicit transaction. A failure goes to the user, who retries.
builder.AddNpgsqlDbContext<BoardDb>("taskboard", settings =>
{
    settings.DisableRetry = true;
    // A silent database must be reported well before the browser gives up after 20 seconds. Otherwise
    // the server could still apply a change after the user was told that nobody answered.
    settings.ConnectionString = new NpgsqlConnectionStringBuilder(settings.ConnectionString)
    {
        Timeout = 3,
        CommandTimeout = 4,
    }.ConnectionString;
});

builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
builder.Services.AddIdentityCore<AppUser>(o => o.User.RequireUniqueEmail = true)
    .AddEntityFrameworkStores<BoardDb>()
    .AddSignInManager();
builder.Services.ConfigureApplicationCookie(o =>
{
    o.Cookie.Name = "TaskBoard";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Strict;
    // An API answers with a status code, not with a redirect to a page.
    o.Events.OnRedirectToLogin = c => { c.Response.StatusCode = 401; return Task.CompletedTask; };
    o.Events.OnRedirectToAccessDenied = c => { c.Response.StatusCode = 403; return Task.CompletedTask; };
});
// Everything needs a signed-in user unless it says otherwise.
builder.Services.AddAuthorization(o =>
    o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
builder.Services.AddScoped<BoardChanges>();

var app = builder.Build();

app.Use((context, next) =>
{
    var headers = context.Response.Headers;
    context.Response.OnStarting(() =>
    {
        headers.ContentSecurityPolicy =
            "default-src 'self'; script-src 'self' 'wasm-unsafe-eval'; style-src 'self' 'unsafe-inline'; " +
            "img-src 'self' data:; font-src 'self' data:; object-src 'none'; base-uri 'self'; " +
            "form-action 'self'; frame-ancestors 'none'";
        headers.XContentTypeOptions = "nosniff";
        headers.XFrameOptions = "DENY";
        headers["Referrer-Policy"] = "no-referrer";
        if (context.Request.Path.StartsWithSegments("/api")) headers.CacheControl = "no-store";
        return Task.CompletedTask;
    });
    return next(context);
});

app.UseExceptionHandler(errors => errors.Run(context =>
{
    var error = context.Features.Get<IExceptionHandlerFeature>()?.Error;
    if (error is BadHttpRequestException bad)
        return Results.Problem("The request could not be read.", statusCode: bad.StatusCode).ExecuteAsync(context);
    var databaseFailed = false;
    for (var e = error; e is not null; e = e.InnerException)
        databaseFailed |= e is DbException or TimeoutException;
    return (databaseFailed
            ? Results.Problem("The database is not available. Try again in a moment.", statusCode: 503)
            : Results.Problem("Something went wrong on the server.", statusCode: 500))
        .ExecuteAsync(context);
}));

app.Use((context, next) =>
{
    var request = context.Request;
    var changes = !HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method);
    if (changes && request.Path.StartsWithSegments("/api") && !request.Headers.ContainsKey(Api.AntiForgeryHeader))
        return Results.Problem("The request did not come from the application.", statusCode: 400)
            .ExecuteAsync(context);
    return next(context);
});

app.UseAuthentication();
app.UseAuthorization();

app.MapAuth();
app.MapBoards();
app.MapMembers();
app.MapContent();

app.MapStaticAssets().AllowAnonymous();
// An unknown API address is an error, not the start page.
app.Map("/api/{**rest}", () => Results.NotFound());
app.MapFallbackToFile("index.html").AllowAnonymous();

await DatabaseSetup.Run(app);
await app.RunAsync();

public partial class Program;
