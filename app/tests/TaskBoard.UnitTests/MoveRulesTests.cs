using TaskBoard.Web.Features.Cards;

namespace TaskBoard.UnitTests;

public sealed class MoveRulesTests
{
    private static readonly Guid Here = Guid.NewGuid(), There = Guid.NewGuid();

    [Fact]
    public void A_card_that_is_where_the_user_saw_it_can_move() =>
        Assert.Null(MoveRules.Refusal(archived: false, actualList: Here, expectedList: Here, targetRemoved: false));

    [Theory]
    [InlineData(true, false, false, MoveRules.Archived)]
    [InlineData(false, true, false, MoveRules.MovedElsewhere)]
    [InlineData(false, false, true, MoveRules.ListRemoved)]
    public void A_move_based_on_an_outdated_board_is_refused(bool archived, bool moved, bool targetRemoved, string expected) =>
        Assert.Equal(expected, MoveRules.Refusal(archived, moved ? There : Here, Here, targetRemoved));
}
