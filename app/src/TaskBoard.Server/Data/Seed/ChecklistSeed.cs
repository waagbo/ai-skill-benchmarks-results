using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Server.Data.Seed;

/// <summary>The Checklists of <c>TASK.md</c>. Those of the pricing page are the card screenshot's.</summary>
public sealed class ChecklistSeed : ISeedStep
{
    public int Order => 500;

    public async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();

        await AddAsync(CardSeed.CustomerQuotes, ticked: 0,
            "Pick the customers to ask", "Write the request", "Get permission to publish",
            "Choose quotes for the home page");
        await AddAsync(CardSeed.PricingPage, ticked: 3,
            "Compare three layouts", "Agree on the plan names", "Draw the desktop version", "Draw the tablet version",
            "Review with sales");
        await AddAsync(CardSeed.BlogMove, ticked: 6,
            "Export the old posts", "Build the post template", "Map authors and tags", "Import the posts",
            "Move the images", "Check the internal links", "Redirect the old addresses", "Proofread the latest posts",
            "Switch off the old blog");
        await AddAsync(CardSeed.AccessibilityAudit, ticked: 4,
            "Try every page by keyboard", "Test with a screen reader", "Measure colour contrast",
            "Write up the findings");
        await AddAsync(CardSeed.StagingEnvironment, ticked: 3,
            "Create the server", "Set up automatic deployment", "Put it behind a password");

        // The first of the items, this many, are ticked.
        async Task AddAsync(string cardTitle, int ticked, params string[] items)
        {
            var card = await db.Cards.SingleAsync(c => c.Title == cardTitle);
            db.ChecklistItems.AddRange(items.Select((text, position) => new ChecklistItem
            {
                CardId = card.Id,
                Text = text,
                Done = position < ticked,
                Position = position,
            }));
        }
    }
}
