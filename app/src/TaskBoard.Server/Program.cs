using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskBoard.Server.Auth;
using TaskBoard.Server.Boards;
using TaskBoard.Server.Data;
using TaskBoard.Server.Web;
using TaskBoard.Shared.Api;

var builder = WebApplication.CreateBuilder(args);
var development = builder.Environment.IsDevelopment();

builder.WebHost.ConfigureKestrel(kestrel => kestrel.AddServerHeader = false);
builder.Services.AddProblemDetails();
builder.Services.AddDbContext<AppDbContext>((services, options) =>
{
    // Short timeouts: a database that does not answer becomes an error the screen can show.
    var connection = new NpgsqlConnectionStringBuilder(
        services.GetRequiredService<IConfiguration>().GetConnectionString("taskboard"))
    {
        Timeout = 5,
        CommandTimeout = 10,
    };
    options.UseNpgsql(connection.ConnectionString);
});
builder.Services.AddSignIn(builder.Configuration, development);
builder.Services.Configure<Limits>(builder.Configuration.GetSection(Limits.Section));

var app = builder.Build();

app.UseErrorAnswers();
app.UseSecurityHeaders();
if (!development)
{
    app.UseHttpsOnly();
}

// Routing here, so that what is marked ShortCircuit below is served before anything that needs the database.
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgeryCheck();

app.MapGet("/health", () => "ok").ShortCircuit();
app.MapAntiforgeryToken();

// Every API route is mapped on this group, which needs a signed-in user.
var api = app.MapGroup("").RequireAuthorization();
api.MapSessionApi();
api.MapBoardApi();
api.Map(ApiRoutes.Api + "/{**unknown}", () => Results.NotFound());

// The client's files are open to all: the sign-in page is part of the client.
app.MapStaticAssets().ShortCircuit();
app.MapFallbackToFile("index.html", new StaticFileOptions
{
    OnPrepareResponse = file => file.Context.Response.Headers.CacheControl = "no-cache",
}).ShortCircuit();

if (development)
{
    await DevelopmentSeed.MigrateAndSeedAsync(app.Services);
}

app.Run();
