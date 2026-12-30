using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Auth;
using TaskBoard.Web.Features.Boards;
using TaskBoard.Web.Features.Cards;
using TaskBoard.Web.Features.Labels;
using TaskBoard.Web.Features.Lists;
using TaskBoard.Web.Features.Members;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();

// No automatic retries: writes use explicit transactions.
builder.AddNpgsqlDbContext<BoardDbContext>("taskboard", settings => settings.DisableRetry = true);
builder.Services.AddSingleton(TimeProvider.System);
// A request body that leaves a field out, or sends null where there must be a value, is refused.
// Otherwise a missing list in a card save would read as "empty" and erase what was there.
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.RespectRequiredConstructorParameters = true;
    options.SerializerOptions.RespectNullableAnnotations = true;
});
builder.AddBoardAuthentication();

var app = builder.Build();

await app.PrepareDatabaseAsync();

// No page of ours belongs in a frame, and a browser should not guess at content types.
app.Use((context, next) =>
{
    context.Response.Headers.XFrameOptions = "DENY";
    context.Response.Headers.XContentTypeOptions = "nosniff";
    return next(context);
});
app.UseAuthentication();
app.RedirectSignedOutPageRequests();
app.UseAuthorization();
app.RequireCsrfHeader();

var api = app.MapGroup("/api");
api.MapAuth();
api.MapBoards();
api.MapLists();
api.MapCards();
api.MapArchive();
api.MapLabels();
api.MapMembers();
// Unknown API paths must not fall through to the client's page.
api.Map("/{**path}", () => TypedResults.NotFound());

// The client's files are what the sign-in page is made of.
app.MapStaticAssets().AllowAnonymous();
app.MapFallbackToFile("index.html").AllowAnonymous();

app.Run();
