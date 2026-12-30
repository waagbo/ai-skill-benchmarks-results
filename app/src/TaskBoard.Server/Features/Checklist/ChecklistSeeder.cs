using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Cards;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Checklist;

public sealed class ChecklistSeeder(AppDbContext database) : ISeeder
{
    public int Order => 50;

    public Task SeedAsync(CancellationToken cancellationToken)
    {
        Add(CardSeeder.CustomerQuotesId, done: 0,
            "Pick five customers to ask", "Write the request", "Collect the replies", "Get permission to publish");
        Add(CardSeeder.PricingPageId, done: 3,
            "Compare three layouts", "Agree on the plan names", "Draw the desktop version", "Draw the tablet version",
            "Review with sales");
        Add(CardSeeder.BlogMoveId, done: 6,
            "List the existing posts", "Choose the new CMS", "Set up the content types", "Write the import script",
            "Import the posts", "Move the images", "Check the links", "Redirect the old addresses", "Switch off the old blog");
        Add(CardSeeder.AccessibilityAuditId, done: 4,
            "Check keyboard navigation", "Check colour contrast", "Test with a screen reader", "Write up the findings");
        Add(CardSeeder.StagingId, done: 3, "Create the server", "Set up deployment", "Protect it with a password");
        return Task.CompletedTask;
    }

    /// <summary>The first <paramref name="done"/> items are ticked.</summary>
    private void Add(Guid cardId, int done, params string[] texts) =>
        database.ChecklistItems.AddRange(texts.Select((text, position) =>
            new ChecklistItemEntity { CardId = cardId, Text = text, Done = position < done, Position = position }));
}
