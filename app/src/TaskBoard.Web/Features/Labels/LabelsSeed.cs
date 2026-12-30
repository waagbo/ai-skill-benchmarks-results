using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data;
using TaskBoard.Web.Data.Seeding;
using TaskBoard.Web.Features.Cards;

namespace TaskBoard.Web.Features.Labels;

/// <summary>The five Labels of <i>Website relaunch</i> and those on its Cards.</summary>
public sealed class LabelsSeed(AppDbContext database) : ISeedStep
{
    private static readonly (string Card, string[] Labels)[] Cards =
    [
        (SeededCards.RedirectMap, ["Content"]),
        (SeededCards.AnalyticsTool, ["Research"]),
        (SeededCards.CustomerQuotes, ["Content", "Marketing"]),
        (SeededCards.PricingPage, ["Design"]),
        (SeededCards.BlogMove, ["Development", "Content"]),
        (SeededCards.AccessibilityAudit, ["Design", "Research"]),
        (SeededCards.ContactForm, ["Development"]),
        (SeededCards.StagingEnvironment, ["Development"]),
    ];

    public int Order => 500;

    public async Task SeedAsync()
    {
        var boardId = await database.Boards.Where(board => board.Name == SeededBoard.Name)
            .Select(board => board.Id).SingleAsync();
        var labels = Label.StartingSet(boardId).ToList();
        database.Labels.AddRange(labels);
        await database.SaveChangesAsync();

        var labelIds = labels.ToDictionary(label => label.Name, label => label.Id);
        var cardIds = await database.Cards.OfBoard(boardId).ToDictionaryAsync(card => card.Title, card => card.Id);
        foreach (var (card, names) in Cards)
        {
            database.CardLabels.AddRange(names.Select((name, position) =>
                new CardLabel { CardId = cardIds[card], LabelId = labelIds[name], Position = position }));
        }

        await database.SaveChangesAsync();
    }
}
