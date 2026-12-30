using Microsoft.AspNetCore.Identity;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Auth;
using TaskBoard.Server.Features.Cards;
using TaskBoard.Server.Features.Lists;
using TaskBoard.Shared.Ordering;

namespace TaskBoard.Server.Features.Boards;

/// <summary>The Board of TASK.md. Runs after the Users are seeded.</summary>
public static class BoardSeed
{
    public static async Task RunAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var users = services.GetRequiredService<UserManager<AppUser>>();
        var alice = (await users.FindByEmailAsync("alice@example.test"))!;
        var bob = (await users.FindByEmailAsync("bob@example.test"))!;

        var board = NewBoard.Add(db, "Website relaunch", alice.Id);
        board.Members.Add(new BoardMember { UserId = bob.Id });

        string? listRank = null;
        AddList("Backlog", "Write the redirect map", "Choose an analytics tool", "Collect customer quotes");
        AddList("In progress", "Design the pricing page", "Move the blog to the new CMS");
        AddList("Review", "Accessibility audit", "Contact form with spam filter");
        AddList("Done", "Set up the staging environment");

        await db.SaveChangesAsync();

        void AddList(string name, params string[] titles)
        {
            listRank = Rank.Between(listRank, null);
            var list = new BoardList { Id = Guid.CreateVersion7(), BoardId = board.Id, Name = name, Rank = listRank };
            db.Add(list);

            string? cardRank = null;
            foreach (var title in titles)
            {
                cardRank = Rank.Between(cardRank, null);
                db.Add(new Card { Id = Guid.CreateVersion7(), ListId = list.Id, Title = title, Rank = cardRank });
            }
        }
    }
}
