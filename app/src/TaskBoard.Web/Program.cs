using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Auth;
using TaskBoard.Web.Features.Boards;
using TaskBoard.Web.Features.Cards;
using TaskBoard.Web.Features.Comments;
using TaskBoard.Web.Features.Labels;
using TaskBoard.Web.Features.Lists;
using TaskBoard.Web.Features.Members;
using TaskBoard.Web.Security;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddNpgsqlDbContext<BoardDbContext>("taskboard", settings => settings.DisableRetry = true);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddProblemDetails();
builder.AddSignIn();
builder.AddSecurity();

var app = builder.Build();

await app.PrepareDatabaseAsync();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseSecurityHeaders();
app.UseCsrfHeader(); // before authentication: a forged request must not touch a session
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapDefaultEndpoints();

var api = app.MapGroup("/api").RequireAuthorization();
api.MapAuth();
api.MapBoards();
api.MapCards();
api.MapComments();
api.MapLists();
api.MapMembers();
api.MapLabels();

// Unknown API paths are not client routes.
app.Map("/api/{**path}", () => Results.NotFound());
app.MapStaticAssets();
app.MapFallbackToFile("index.html");

app.Run();
