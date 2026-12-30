using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Server.Data.Seed;

/// <summary>The Lists of <c>TASK.md</c>. Later steps find them by name.</summary>
public sealed class ListSeed : ISeedStep
{
    public const string Backlog = "Backlog";
    public const string InProgress = "In progress";
    public const string Review = "Review";
    public const string Done = "Done";

    public int Order => 300;

    public async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var board = await db.Boards.SingleAsync(b => b.Name == BoardSeed.WebsiteRelaunch);

        string[] names = [Backlog, InProgress, Review, Done];
        db.Lists.AddRange(names.Select((name, position) =>
            new BoardList { BoardId = board.Id, Name = name, Position = position }));
    }
}
