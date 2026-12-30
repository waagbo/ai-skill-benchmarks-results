using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data;
using TaskBoard.Web.Data.Seeding;

namespace TaskBoard.Web.Features.DueDates;

/// <summary>The dates are counted from the server's local date on the day of seeding.</summary>
public sealed class DueDatesSeed(AppDbContext database) : ISeedStep
{
    private static readonly Dictionary<string, int> DaysFromToday = new()
    {
        [SeededCards.AnalyticsTool] = 14,
        [SeededCards.PricingPage] = 2,
        [SeededCards.BlogMove] = -1,
        [SeededCards.AccessibilityAudit] = 1,
    };

    public int Order => 600;

    public async Task SeedAsync()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var titles = DaysFromToday.Keys.ToList();
        var cards = await database.Cards.Where(card => titles.Contains(card.Title)).ToListAsync();
        foreach (var card in cards)
        {
            card.DueDate = today.AddDays(DaysFromToday[card.Title]);
        }

        await database.SaveChangesAsync();
    }
}
