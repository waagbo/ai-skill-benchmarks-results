using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Lists;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Cards;

/// <summary>
/// The seeded Cards, with titles and descriptions only. A feature seeds its own share of them in its own seeder with
/// a higher <see cref="ISeeder.Order"/> (50), finding each by its id here.
/// </summary>
public sealed class CardSeeder(AppDbContext database) : ISeeder
{
    public static readonly Guid RedirectMapId = Id(1);
    public static readonly Guid AnalyticsToolId = Id(2);
    public static readonly Guid CustomerQuotesId = Id(3);
    public static readonly Guid PricingPageId = Id(4);
    public static readonly Guid BlogMoveId = Id(5);
    public static readonly Guid AccessibilityAuditId = Id(6);
    public static readonly Guid ContactFormId = Id(7);
    public static readonly Guid StagingId = Id(8);

    public int Order => 40;

    public Task SeedAsync(CancellationToken cancellationToken)
    {
        Add(ListSeeder.BacklogId, 0, RedirectMapId, "Write the redirect map");
        Add(ListSeeder.BacklogId, 1, AnalyticsToolId, "Choose an analytics tool");
        Add(ListSeeder.BacklogId, 2, CustomerQuotesId, "Collect customer quotes");
        Add(ListSeeder.InProgressId, 0, PricingPageId, "Design the pricing page",
            "Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans.");
        Add(ListSeeder.InProgressId, 1, BlogMoveId, "Move the blog to the new CMS");
        Add(ListSeeder.ReviewId, 0, AccessibilityAuditId, "Accessibility audit");
        Add(ListSeeder.ReviewId, 1, ContactFormId, "Contact form with spam filter");
        Add(ListSeeder.DoneId, 0, StagingId, "Set up the staging environment");
        return Task.CompletedTask;
    }

    private void Add(Guid listId, int position, Guid id, string title, string description = "") =>
        database.Cards.Add(new Card { Id = id, ListId = listId, Position = position, Title = title, Description = description });

    private static Guid Id(int number) => new($"c4a7d9e2-5b18-4f6a-b3c0-7e2d9a15{number:D4}");
}
