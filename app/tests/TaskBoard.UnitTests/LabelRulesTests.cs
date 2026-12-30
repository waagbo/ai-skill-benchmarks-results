using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Cards;
using TaskBoard.Web.Features.Labels;

namespace TaskBoard.UnitTests;

public sealed class LabelRulesTests
{
    private static readonly Label Design = new() { Name = "Design", NormalizedName = "DESIGN" };

    [Theory]
    [InlineData("Legal", true)]
    [InlineData("Design", false)]
    [InlineData("  dESIGN ", false)]
    [InlineData("", false)]
    [InlineData("a name of exactly thirty chars", true)]
    [InlineData("a name of exactly thirty-one ch", false)]
    public void A_label_name_has_1_to_30_characters_and_is_unique_on_the_board_ignoring_case(
        string name, bool accepted) =>
        Assert.Equal(accepted, LabelRules.Check(name, [Design], renaming: null) is null);

    [Fact]
    public void A_label_may_be_renamed_to_its_own_name_in_another_case() =>
        Assert.Null(LabelRules.Check("DESIGN", [Design], renaming: Design.Id));

    [Fact]
    public void A_card_keeps_labels_and_people_in_the_order_they_were_added()
    {
        var (a, b, c) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var card = new Card { Title = "card" };
        card.Labels.Add(new CardLabel { LabelId = a, Position = 0 });
        var kept = card.Labels[0];

        var error = CardLinkRules.Apply(card, [b, a], [c], boardLabels: [a, b], members: [c]);

        Assert.Null(error);
        Assert.Equal([b, a], card.Labels.OrderBy(l => l.Position).Select(l => l.LabelId));
        Assert.Same(kept, card.Labels.Single(l => l.LabelId == a));
        Assert.Equal([c], card.Assignees.Select(x => x.UserId));
    }

    [Fact]
    public void Only_the_boards_labels_and_members_can_be_put_on_a_card()
    {
        var (mine, other) = (Guid.NewGuid(), Guid.NewGuid());
        var card = new Card { Title = "card" };

        Assert.NotNull(CardLinkRules.Apply(card, [other], [], boardLabels: [mine], members: [mine]));
        Assert.NotNull(CardLinkRules.Apply(card, [], [other], boardLabels: [mine], members: [mine]));
        Assert.Empty(card.Labels);
        Assert.Empty(card.Assignees);
    }
}
