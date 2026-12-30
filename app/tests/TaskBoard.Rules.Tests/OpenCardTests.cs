using TaskBoard.Shared.Rules;

namespace TaskBoard.Rules.Tests;

public sealed class OpenCardTests
{
    [Fact]
    public void A_Card_the_Board_has_with_a_newer_version_has_been_changed() =>
        Assert.Equal(OpenCardState.Changed, OpenCard.StateOf(opened: 3, onBoard: 4));

    [Theory]
    [InlineData(3)]
    // The Board can be from before a change that the dialog's own, later, read has in it.
    [InlineData(2)]
    public void A_Card_the_Board_has_with_no_newer_version_is_unchanged(int onBoard) =>
        Assert.Equal(OpenCardState.Unchanged, OpenCard.StateOf(opened: 3, onBoard));

    [Fact]
    public void A_Card_the_Board_no_longer_has_is_gone() =>
        Assert.Equal(OpenCardState.Gone, OpenCard.StateOf(opened: 3, onBoard: null));
}
