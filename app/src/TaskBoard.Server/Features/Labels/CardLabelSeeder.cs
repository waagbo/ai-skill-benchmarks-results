using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Cards;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Labels;

public sealed class CardLabelSeeder(AppDbContext database) : ISeeder
{
    public int Order => 50;

    public Task SeedAsync(CancellationToken cancellationToken)
    {
        Put(CardSeeder.RedirectMapId, "Content");
        Put(CardSeeder.AnalyticsToolId, "Research");
        Put(CardSeeder.CustomerQuotesId, "Content", "Marketing");
        Put(CardSeeder.PricingPageId, "Design");
        Put(CardSeeder.BlogMoveId, "Development", "Content");
        Put(CardSeeder.AccessibilityAuditId, "Design", "Research");
        Put(CardSeeder.ContactFormId, "Development");
        Put(CardSeeder.StagingId, "Development");
        return Task.CompletedTask;
    }

    // The seeded Board is the only one, so a name picks one Label among those the context holds.
    private void Put(Guid cardId, params string[] names) =>
        database.CardLabels.AddRange(names.Select((name, position) =>
            new CardLabel { CardId = cardId, LabelId = database.Labels.Local.Single(label => label.Name == name).Id, Position = position }));
}
