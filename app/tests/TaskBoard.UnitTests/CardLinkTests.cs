using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Cards;

namespace TaskBoard.UnitTests;

public sealed class CardLinkTests
{
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid();

    [Fact]
    public void Only_what_the_board_has_can_be_put_on_a_card()
    {
        Assert.True(CardRules.AllFromBoard([A], [A, B]));
        Assert.False(CardRules.AllFromBoard([A, Guid.NewGuid()], [A, B]));
    }

    [Fact]
    public void Labels_and_assignees_follow_the_order_sent_without_duplicates()
    {
        var card = new Card { Title = "c" };
        card.Labels.Add(new CardLabel { LabelId = A });

        CardEdits.ApplyLabels(card, [B, A, B]);
        CardEdits.ApplyAssignees(card, [A, A]);

        Assert.Equal([B, A], card.Labels.OrderBy(l => l.Position).Select(l => l.LabelId));
        Assert.Equal([A], card.Assignees.Select(a => a.UserId));
    }
}
