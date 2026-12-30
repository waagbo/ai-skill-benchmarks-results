using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Server.Data.Seed;

/// <summary>The Board of <c>TASK.md</c>. Later steps find it by <see cref="WebsiteRelaunch"/>.</summary>
public sealed class BoardSeed : ISeedStep
{
    public const string WebsiteRelaunch = "Website relaunch";

    public int Order => 200;

    public async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var alice = await db.Users.SingleAsync(u => u.Email == UserSeed.Alice);
        var bob = await db.Users.SingleAsync(u => u.Email == UserSeed.Bob);

        var board = new Board
        {
            Name = WebsiteRelaunch,
            Members =
            {
                new Membership { UserId = alice.Id, Role = BoardRole.Owner },
                new Membership { UserId = bob.Id, Role = BoardRole.Editor },
            },
        };
        board.Labels.AddRange(Label.StartingSet());
        db.Boards.Add(board);
    }
}
