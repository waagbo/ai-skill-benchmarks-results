using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Server.Data.Seed;

/// <summary>The Assignees of the Cards of <c>TASK.md</c>.</summary>
public sealed class AssigneeSeed : ISeedStep
{
    public int Order => 500;

    public async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var board = await db.Boards.SingleAsync(b => b.Name == BoardSeed.WebsiteRelaunch);
        var alice = await db.Users.SingleAsync(u => u.Email == UserSeed.Alice);
        var bob = await db.Users.SingleAsync(u => u.Email == UserSeed.Bob);
        var cards = await db.CardsOf(board.Id).ToDictionaryAsync(c => c.Title, c => c.Id);

        Assign(CardSeed.AnalyticsTool, bob);
        Assign(CardSeed.PricingPage, alice);
        Assign(CardSeed.BlogMove, alice, bob);
        Assign(CardSeed.AccessibilityAudit, bob);
        Assign(CardSeed.ContactForm, alice);
        Assign(CardSeed.StagingEnvironment, bob);

        void Assign(string card, params AppUser[] users) =>
            db.Assignees.AddRange(users.Select(user =>
                new Assignee { CardId = cards[card], BoardId = board.Id, UserId = user.Id }));
    }
}
