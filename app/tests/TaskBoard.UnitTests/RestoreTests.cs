using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public class RestoreTests
{
    private static readonly Guid Original = Guid.NewGuid(), Other = Guid.NewGuid(), Gone = Guid.NewGuid();

    [Fact]
    public void A_restored_card_returns_to_the_list_it_came_from_whatever_was_chosen() =>
        Assert.Equal(Original, Restore.Target(Original, [Original, Other], Other));

    [Fact]
    public void If_that_list_is_gone_the_chosen_list_is_used() =>
        Assert.Equal(Other, Restore.Target(Gone, [Original, Other], Other));

    [Theory]
    [InlineData(false)] // nothing chosen
    [InlineData(true)]  // the choice is gone too
    public void Without_a_usable_choice_there_is_no_target(bool choseSomethingGone) =>
        Assert.Null(Restore.Target(Gone, [Original], choseSomethingGone ? Other : null));

    [Fact]
    public void A_board_without_lists_has_no_target() => Assert.Null(Restore.Target(Gone, [], null));
}
