using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Server.Data.Seed;

/// <summary>The Due dates of <c>TASK.md</c>, relative to the day of seeding.</summary>
public sealed class DueDateSeed : ISeedStep
{
    public int Order => 500;

    public async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var board = await db.Boards.SingleAsync(b => b.Name == BoardSeed.WebsiteRelaunch);
        var cards = await db.CardsOf(board.Id).ToDictionaryAsync(c => c.Title);
        var today = DateOnly.FromDateTime(DateTime.Today);

        cards[CardSeed.AnalyticsTool].DueDate = today.AddDays(14);
        cards[CardSeed.PricingPage].DueDate = today.AddDays(2);
        cards[CardSeed.BlogMove].DueDate = today.AddDays(-1);
        cards[CardSeed.AccessibilityAudit].DueDate = today.AddDays(1);
    }
}
