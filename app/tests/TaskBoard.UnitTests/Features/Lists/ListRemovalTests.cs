using TaskBoard.Rules.Lists;

namespace TaskBoard.UnitTests.Features.Lists;

public class ListRemovalTests
{
    [Fact]
    public void An_empty_list_can_be_removed() => Assert.True(ListRemoval.IsAllowed([]));

    [Fact]
    public void Archived_cards_do_not_keep_a_list() => Assert.True(ListRemoval.IsAllowed([true, true]));

    [Fact]
    public void A_list_holding_a_card_cannot_be_removed() => Assert.False(ListRemoval.IsAllowed([true, false]));
}
