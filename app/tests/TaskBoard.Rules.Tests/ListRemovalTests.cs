using TaskBoard.Shared.Rules;

namespace TaskBoard.Rules.Tests;

public sealed class ListRemovalTests
{
    [Fact]
    public void A_List_without_Cards_other_than_Archived_cards_can_be_removed() =>
        Assert.True(ListRemoval.CanRemove(0));

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void A_List_that_holds_a_Card_that_is_not_archived_cannot_be_removed(int cards) =>
        Assert.False(ListRemoval.CanRemove(cards));
}
