using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Members;

namespace TaskBoard.UnitTests;

public sealed class MemberRulesTests
{
    [Fact]
    public void Removing_a_person_takes_them_off_the_cards_and_only_those_cards_change()
    {
        var (bob, alice) = (Guid.NewGuid(), Guid.NewGuid());
        var shared = CardWith(bob, alice);
        var archived = CardWith(bob);
        archived.ArchivedAt = DateTimeOffset.UtcNow;
        var other = CardWith(alice);

        MemberRules.Unassign([shared, archived, other], bob);

        Assert.Equal([alice], shared.Assignees.Select(a => a.UserId));
        Assert.Equal(0, shared.Assignees[0].Position);
        Assert.Empty(archived.Assignees);
        Assert.Equal([2, 2, 1], new[] { shared, archived, other }.Select(c => c.Version));
    }

    private static Card CardWith(params Guid[] people)
    {
        var card = new Card { Title = "card" };
        card.Assignees.AddRange(people.Select((id, i) => new CardAssignee { UserId = id, Position = i }));
        return card;
    }
}
