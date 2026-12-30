using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Cards;

namespace TaskBoard.Server.Features.Labels;

/// <summary>The Card Labels of TASK.md. Runs after the Board is seeded.</summary>
public static class LabelSeed
{
    public static async Task RunAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var labels = await db.Set<Label>().ToDictionaryAsync(l => l.Name, l => l.Id);
        var cards = await db.Set<Card>().ToDictionaryAsync(c => c.Title, c => c.Id);

        On("Write the redirect map", "Content");
        On("Choose an analytics tool", "Research");
        On("Collect customer quotes", "Content", "Marketing");
        On("Design the pricing page", "Design");
        On("Move the blog to the new CMS", "Development", "Content");
        On("Accessibility audit", "Design", "Research");
        On("Contact form with spam filter", "Development");
        On("Set up the staging environment", "Development");

        await db.SaveChangesAsync();

        void On(string card, params string[] names)
        {
            for (var position = 0; position < names.Length; position++)
                db.Add(new CardLabel { CardId = cards[card], LabelId = labels[names[position]], Position = position });
        }
    }
}
