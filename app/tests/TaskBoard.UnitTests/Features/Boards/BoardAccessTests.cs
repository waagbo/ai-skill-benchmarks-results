using TaskBoard.Rules.Boards;

namespace TaskBoard.UnitTests.Features.Boards;

public class BoardAccessTests
{
    [Theory]
    [InlineData(BoardRole.Owner, BoardAction.Use, BoardAccessResult.Allowed)]
    [InlineData(BoardRole.Owner, BoardAction.Manage, BoardAccessResult.Allowed)]
    [InlineData(BoardRole.Member, BoardAction.Use, BoardAccessResult.Allowed)]
    [InlineData(BoardRole.Member, BoardAction.Manage, BoardAccessResult.Forbidden)]
    [InlineData(null, BoardAction.Use, BoardAccessResult.NotFound)]
    [InlineData(null, BoardAction.Manage, BoardAccessResult.NotFound)]
    public void Access_depends_on_the_role_on_the_board(BoardRole? role, BoardAction action, BoardAccessResult expected) =>
        Assert.Equal(expected, BoardAccess.Check(role, action));

    [Theory]
    [InlineData(BoardRole.Owner, false)]
    [InlineData(BoardRole.Member, true)]
    public void Everyone_but_the_owner_can_be_removed(BoardRole role, bool expected) =>
        Assert.Equal(expected, BoardAccess.CanBeRemoved(role));
}
