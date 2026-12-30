using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TaskBoard.Server.Api;
using TaskBoard.Server.Data;
using TaskBoard.Server.Security;
using TaskBoard.Shared;

var builder = WebApplication.CreateBuilder(args);
var development = builder.Environment.IsDevelopment();
var secureCookies = development ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDbContext<AppDbContext>((services, options) => options.UseNpgsql(
    services.GetRequiredService<IConfiguration>().GetConnectionString("taskboard")));
builder.Services.AddHostedService<DatabaseStartup>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<BoardAccess>();

builder.Services.AddIdentityCore<User>(options =>
    {
        var lockout = builder.Configuration.GetSection("Lockout");
        options.Lockout.MaxFailedAccessAttempts = lockout.GetValue("MaxFailedAccessAttempts", 5);
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(lockout.GetValue("Minutes", 5.0));
        options.User.RequireUniqueEmail = true;
    })
    .AddSignInManager()
    .AddEntityFrameworkStores<AppDbContext>();

builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
builder.Services.AddSingleton<DatabaseSessionStore>();
builder.Services.AddOptions<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme)
    .Configure<DatabaseSessionStore, TimeProvider>((options, sessions, clock) =>
    {
        options.SessionStore = sessions;
        options.TimeProvider = clock;
        options.Cookie.Name = "taskboard.session";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = secureCookies;
        options.ExpireTimeSpan = TimeSpan.FromDays(14);
        options.SlidingExpiration = true;
        // By default a session is only extended after half its life. "14 days without use" needs every use to count.
        options.Events.OnCheckSlidingExpiration = context =>
        {
            context.ShouldRenew = context.ElapsedTime > TimeSpan.FromMinutes(1);
            return Task.CompletedTask;
        };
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
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-XSRF-TOKEN";
    options.Cookie.Name = "taskboard.antiforgery";
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = secureCookies;
});
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
builder.Services.AddHsts(options => options.MaxAge = TimeSpan.FromDays(365));

var app = builder.Build();

app.UseSecurityHeaders();
app.UseExceptionHandler(_ => { });
if (!development)
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseBlazorFrameworkFiles();
// Every other address outside the API is the application's page. It is served here, before the session is read from the
// database, so that a reload during an outage still gets the application, which then says what is wrong.
app.Use((context, next) =>
{
    var path = context.Request.Path;
    if (!path.StartsWithSegments("/api") && !Path.HasExtension(path.Value))
    {
        context.Request.Path = "/index.html";
    }

    return next(context);
});
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// Every change carries the antiforgery token. This comes after authorization, so signed out stays 401.
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api")
        && !HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
    {
        try
        {
            await context.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(context);
        }
        catch (AntiforgeryValidationException)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new ErrorDto("The request was refused. Try again.", ErrorCodes.Antiforgery));
            return;
        }
    }

    await next(context);
});

var api = app.MapGroup("/api").RequireAuthorization();
app.MapSessionEndpoints(api);
api.MapBoardEndpoints();
var oneBoard = api.MapGroup("/boards/{boardId:guid}");
oneBoard.MapListEndpoints();
oneBoard.MapCardEndpoints();
oneBoard.MapMemberEndpoints();
oneBoard.MapLabelEndpoints();

// Unknown API routes are refused like the known ones, and never answered with the page.
api.Map("/{**path}", () => Problems.NotFound("There is nothing at this address."));

app.Run();

public partial class Program;
