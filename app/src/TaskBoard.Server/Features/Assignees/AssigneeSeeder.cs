using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Cards;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Assignees;

public sealed class AssigneeSeeder(AppDbContext database) : ISeeder
{
    public int Order => 50;

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var alice = await UserIdAsync("alice@example.test", cancellationToken);
        var bob = await UserIdAsync("bob@example.test", cancellationToken);

        Assign(CardSeeder.AnalyticsToolId, bob);
        Assign(CardSeeder.PricingPageId, alice);
        Assign(CardSeeder.BlogMoveId, alice, bob);
        Assign(CardSeeder.AccessibilityAuditId, bob);
        Assign(CardSeeder.ContactFormId, alice);
        Assign(CardSeeder.StagingId, bob);
    }

    private Task<Guid> UserIdAsync(string email, CancellationToken cancellationToken) =>
        database.Users.Where(user => user.Email == email).Select(user => user.Id).SingleAsync(cancellationToken);

    private void Assign(Guid cardId, params Guid[] userIds) =>
        database.CardAssignees.AddRange(userIds.Select(userId => new CardAssignee { CardId = cardId, UserId = userId }));
}
