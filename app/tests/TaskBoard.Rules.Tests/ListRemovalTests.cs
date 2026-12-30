namespace TaskBoard.Rules.Tests;

public class ListRemovalTests
{
    [Fact]
    public void A_List_without_Cards_can_be_removed() => Assert.True(ListRemoval.IsAllowed(cards: 0));

    [Theory]
    [InlineData(1)]
    [InlineData(12)]
    public void A_List_with_Cards_cannot(int cards) => Assert.False(ListRemoval.IsAllowed(cards));
}
