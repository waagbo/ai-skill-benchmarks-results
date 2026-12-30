using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data;
using TaskBoard.Web.Data.Seeding;

namespace TaskBoard.Web.Features.Assignees;

public sealed class AssigneesSeed(AppDbContext database) : ISeedStep
{
    private const string Alice = "alice@example.test";
    private const string Bob = "bob@example.test";

    private static readonly (string Card, string[] Emails)[] Assigned =
    [
        (SeededCards.AnalyticsTool, [Bob]),
        (SeededCards.PricingPage, [Alice]),
        (SeededCards.BlogMove, [Alice, Bob]),
        (SeededCards.AccessibilityAudit, [Bob]),
        (SeededCards.ContactForm, [Alice]),
        (SeededCards.StagingEnvironment, [Bob]),
    ];

    public int Order => 800;

    public async Task SeedAsync()
    {
        // Seeding fills an empty database only, so a title names one Card.
        var cards = await database.Cards.ToDictionaryAsync(card => card.Title, card => card.Id);
        var users = await database.Users.ToDictionaryAsync(user => user.Email!, user => user.Id);
        database.CardAssignees.AddRange(Assigned.SelectMany(assigned => assigned.Emails.Select(
            email => new CardAssignee { CardId = cards[assigned.Card], UserId = users[email] })));
        await database.SaveChangesAsync();
    }
}
