using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Server.Data.Seed;

/// <summary>The Labels on the Cards of <c>TASK.md</c>. The Board has its Labels already.</summary>
public sealed class CardLabelSeed : ISeedStep
{
    public int Order => 500;

    public async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var board = await db.Boards.SingleAsync(b => b.Name == BoardSeed.WebsiteRelaunch);
        var labels = await db.LabelsOf(board.Id).ToDictionaryAsync(l => l.Name, l => l.Id);
        var cards = await db.CardsOf(board.Id).ToDictionaryAsync(c => c.Title, c => c.Id);

        Put(CardSeed.RedirectMap, "Content");
        Put(CardSeed.AnalyticsTool, "Research");
        Put(CardSeed.CustomerQuotes, "Content", "Marketing");
        Put(CardSeed.PricingPage, "Design");
        Put(CardSeed.BlogMove, "Development", "Content");
        Put(CardSeed.AccessibilityAudit, "Design", "Research");
        Put(CardSeed.ContactForm, "Development");
        Put(CardSeed.StagingEnvironment, "Development");

        void Put(string card, params string[] names) =>
            db.CardLabels.AddRange(names.Select((name, position) =>
                new CardLabel { CardId = cards[card], LabelId = labels[name], Position = position }));
    }
}
