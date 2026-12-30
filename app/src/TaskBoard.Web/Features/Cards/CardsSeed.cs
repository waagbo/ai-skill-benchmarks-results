using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data;
using TaskBoard.Web.Data.Seeding;

namespace TaskBoard.Web.Features.Cards;

/// <summary>The Cards alone. What else they carry is seeded by later steps, which find them by title.</summary>
public sealed class CardsSeed(AppDbContext database) : ISeedStep
{
    private static readonly (string List, string[] Titles)[] Cards =
    [
        ("Backlog", [SeededCards.RedirectMap, SeededCards.AnalyticsTool, SeededCards.CustomerQuotes]),
        ("In progress", [SeededCards.PricingPage, SeededCards.BlogMove]),
        ("Review", [SeededCards.AccessibilityAudit, SeededCards.ContactForm]),
        ("Done", [SeededCards.StagingEnvironment]),
    ];

    private const string PricingPageDescription =
        "Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans.";

    public int Order => 400;

    public async Task SeedAsync()
    {
        var lists = await database.Lists
            .Where(list => database.Boards.Any(board => board.Id == list.BoardId && board.Name == SeededBoard.Name))
            .ToDictionaryAsync(list => list.Name, list => list.Id);
        foreach (var (list, titles) in Cards)
        {
            database.Cards.AddRange(titles.Select((title, position) => new Card
            {
                ListId = lists[list],
                Title = title,
                Description = title == SeededCards.PricingPage ? PricingPageDescription : "",
                Position = position,
            }));
        }

        await database.SaveChangesAsync();
    }
}
