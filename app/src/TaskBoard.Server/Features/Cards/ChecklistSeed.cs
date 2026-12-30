using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Features.Cards;

/// <summary>The Checklists of TASK.md. Runs after the Board is seeded.</summary>
public static class ChecklistSeed
{
    public static async Task RunAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();

        await Add("Collect customer quotes", done: 0,
            "Pick the customers to ask", "Write the request", "Send the request", "Get permission to publish");
        await Add("Design the pricing page", done: 3,
            "Compare three layouts", "Agree on the plan names", "Draw the desktop version",
            "Draw the tablet version", "Review with sales");
        await Add("Move the blog to the new CMS", done: 6,
            "Export the old posts", "Set up the content types", "Import the posts", "Move the images",
            "Recreate the categories", "Check the author pages", "Redirect the old addresses",
            "Proofread the imported posts", "Switch off the old blog");
        await Add("Accessibility audit", done: 4,
            "Check keyboard navigation", "Check colour contrast", "Test with a screen reader", "Write up the findings");
        await Add("Set up the staging environment", done: 3,
            "Create the server", "Set up deployment", "Protect it with a password");

        await db.SaveChangesAsync();

        async Task Add(string title, int done, params string[] items)
        {
            var cardId = await db.Set<Card>().Where(c => c.Title == title).Select(c => c.Id).SingleAsync();
            db.AddRange(items.Select((text, i) =>
                new ChecklistItem { CardId = cardId, Position = i, Text = text, Done = i < done }));
        }
    }
}
