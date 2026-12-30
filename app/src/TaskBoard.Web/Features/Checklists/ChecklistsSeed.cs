using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data;
using TaskBoard.Web.Data.Seeding;

namespace TaskBoard.Web.Features.Checklists;

public sealed class ChecklistsSeed(AppDbContext database) : ISeedStep
{
    // The items of each Card, top to bottom: the first so many are ticked.
    private static readonly (string Card, int Ticked, string[] Items)[] Checklists =
    [
        (SeededCards.CustomerQuotes, 0,
            ["Pick five customers", "Write the questions", "Ask for permission to quote", "Edit the answers"]),
        (SeededCards.PricingPage, 3,
            [
                "Compare three layouts", "Agree on the plan names", "Draw the desktop version",
                "Draw the tablet version", "Review with sales",
            ]),
        (SeededCards.BlogMove, 6,
            [
                "Export the old posts", "Set up the content types", "Import the posts", "Move the images",
                "Recreate the categories", "Check the author pages", "Redirect the old addresses",
                "Proofread a sample of posts", "Switch the feed over",
            ]),
        (SeededCards.AccessibilityAudit, 4,
            ["Check keyboard use", "Check colour contrast", "Try a screen reader", "Write up the findings"]),
        (SeededCards.StagingEnvironment, 3,
            ["Create the server", "Set up the database", "Deploy the current site"]),
    ];

    public int Order => 700;

    public async Task SeedAsync()
    {
        var cards = await database.Cards
            .Where(card => database.Boards.Any(board => board.Id == card.List.BoardId && board.Name == SeededBoard.Name))
            .ToDictionaryAsync(card => card.Title, card => card.Id);
        foreach (var (card, ticked, items) in Checklists)
        {
            database.ChecklistItems.AddRange(items.Select((text, position) => new ChecklistItem
            {
                CardId = cards[card],
                Text = text,
                Ticked = position < ticked,
                Position = position,
            }));
        }

        await database.SaveChangesAsync();
    }
}
