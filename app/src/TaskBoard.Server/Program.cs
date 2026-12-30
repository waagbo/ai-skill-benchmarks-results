using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Auth;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Features.Cards;
using TaskBoard.Server.Features.Labels;
using TaskBoard.Server.Features.Lists;
using TaskBoard.Server.Features.Members;

var builder = WebApplication.CreateBuilder(args);

// Retries are off so that features can use ordinary transactions.
builder.AddNpgsqlDbContext<AppDbContext>("taskboard", settings => settings.DisableRetry = true);
builder.Services.AddTaskBoardAuth();

var app = builder.Build();

await app.PrepareDatabaseAsync();

app.UseCsrfProtection();
app.UseAuthentication();
app.UseAuthorization();

// The files of the client, including the sign-in page, are public. They hold no data.
app.MapStaticAssets().AllowAnonymous();

// One line per feature.
app.MapArchiveEndpoints();
app.MapAuthEndpoints();
app.MapBoardEndpoints();
app.MapCardEndpoints();
app.MapLabelEndpoints();
app.MapCardMoveEndpoints();
app.MapListEndpoints();
app.MapMemberEndpoints();

app.MapFallback("/api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html").AllowAnonymous();

app.Run();

public partial class Program;
