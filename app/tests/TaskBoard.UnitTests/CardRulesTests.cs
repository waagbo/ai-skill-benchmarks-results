using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public class CardRulesTests
{
    [Theory]
    [InlineData(3, 3, false, CardChange.Allowed)]
    [InlineData(4, 3, false, CardChange.Outdated)]
    [InlineData(3, 3, true, CardChange.Archived)]
    [InlineData(4, 3, true, CardChange.Archived)]
    public void A_change_needs_the_current_version_of_a_card_on_the_board(
        int current, int basedOn, bool archived, CardChange expected) =>
        Assert.Equal(expected, CardRules.CheckChange(current, basedOn, archived));

    [Theory]
    [InlineData(3, 3, true, CardChange.Allowed)]
    [InlineData(4, 3, true, CardChange.Outdated)]
    [InlineData(3, 3, false, CardChange.NotArchived)]
    public void A_restore_needs_the_current_version_of_an_archived_card(
        int current, int basedOn, bool archived, CardChange expected) =>
        Assert.Equal(expected, CardRules.CheckRestore(current, basedOn, archived));

    [Fact]
    public void A_card_is_restored_to_the_list_it_came_from()
    {
        var (original, other) = (Guid.NewGuid(), Guid.NewGuid());

        Assert.Equal(original, CardRules.RestoreTarget(original, [other, original]));
    }

    [Fact]
    public void When_that_list_is_gone_the_user_has_to_choose() =>
        Assert.Null(CardRules.RestoreTarget(Guid.NewGuid(), [Guid.NewGuid()]));
}
