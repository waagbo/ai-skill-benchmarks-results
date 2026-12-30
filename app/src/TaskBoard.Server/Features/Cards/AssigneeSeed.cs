using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Features.Lists;

namespace TaskBoard.Server.Features.Cards;

/// <summary>Who TASK.md assigns to which Card. Runs after the Board is seeded.</summary>
public static class AssigneeSeed
{
    public static async Task RunAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var board = await db.Set<Board>().SingleAsync(b => b.Name == "Website relaunch");
        var cards = await db.Set<Card>()
            .Where(c => db.Set<BoardList>().Any(l => l.Id == c.ListId && l.BoardId == board.Id))
            .ToDictionaryAsync(c => c.Title, c => c.Id);
        var alice = (await db.Users.SingleAsync(u => u.Email == "alice@example.test")).Id;
        var bob = (await db.Users.SingleAsync(u => u.Email == "bob@example.test")).Id;

        Assign("Choose an analytics tool", bob);
        Assign("Design the pricing page", alice);
        Assign("Move the blog to the new CMS", alice, bob);
        Assign("Accessibility audit", bob);
        Assign("Contact form with spam filter", alice);
        Assign("Set up the staging environment", bob);

        await db.SaveChangesAsync();

        void Assign(string title, params Guid[] userIds) =>
            db.AddRange(userIds.Select(userId => new CardAssignee { CardId = cards[title], BoardId = board.Id, UserId = userId }));
    }
}
