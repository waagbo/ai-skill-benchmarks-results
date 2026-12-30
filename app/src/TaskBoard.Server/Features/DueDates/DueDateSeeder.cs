using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Cards;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.DueDates;

public sealed class DueDateSeeder(AppDbContext database) : ISeeder
{
    public int Order => 50;

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        await SetAsync(CardSeeder.AnalyticsToolId, 14);
        await SetAsync(CardSeeder.PricingPageId, 2);
        await SetAsync(CardSeeder.BlogMoveId, -1);
        await SetAsync(CardSeeder.AccessibilityAuditId, 1);

        async Task SetAsync(Guid cardId, int days) =>
            (await database.Cards.FindAsync([cardId], cancellationToken))!.DueDate = today.AddDays(days);
    }
}
