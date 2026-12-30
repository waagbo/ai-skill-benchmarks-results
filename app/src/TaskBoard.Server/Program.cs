using TaskBoard.Data;
using TaskBoard.Server;
using TaskBoard.Server.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddNpgsqlDbContext<TaskBoardDbContext>("taskboard");
builder.Services.AddSignIn();
builder.Services.AddValidation();
builder.Services.ConfigureHttpJsonOptions(
    options => options.SerializerOptions.Converters.Add(new StorableStringConverter()));
// A body that cannot be read gets 400. The default in Development is to throw, which ends up as 500.
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ConflictExceptionHandler>();

var app = builder.Build();

// The schema is current before the first request. The seed data is for development only.
await app.Services.InitializeDatabaseAsync(seedDevelopmentData: app.Environment.IsDevelopment());

app.UseExceptionHandler();

app.MapDefaultEndpoints();

// Everything under /api needs a signed-in user, except signing in.
var api = app.MapGroup("/api").RequireAuthorization();
api.MapAuthEndpoints();
api.MapBoardEndpoints();
// An unknown API path is an error. It must not get the client.
api.MapFallback("{**path}", () => TypedResults.NotFound());

// The server also hosts the Blazor WebAssembly client, so both share one origin. The client is public,
// because it holds the sign-in page. It has no data of its own.
app.MapStaticAssets();
app.MapFallbackToFile("index.html");

app.Run();
