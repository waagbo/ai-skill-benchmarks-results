using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

/// <summary>The roles table in SPEC.md, row by row.</summary>
public class BoardPermissionsTests
{
    [Theory]
    [InlineData(BoardAction.ViewBoard, true, true)]
    [InlineData(BoardAction.EditLists, true, true)]
    [InlineData(BoardAction.EditCards, true, true)]
    [InlineData(BoardAction.RestoreCards, true, true)]
    [InlineData(BoardAction.RemoveList, true, true)]
    [InlineData(BoardAction.EditLabels, true, true)]
    [InlineData(BoardAction.ViewMembers, true, true)]
    [InlineData(BoardAction.ManageMembers, true, false)]
    [InlineData(BoardAction.DeleteBoard, true, false)]
    public void Follows_the_roles_table(BoardAction action, bool owner, bool member)
    {
        Assert.Equal(owner, BoardPermissions.Allows(BoardRole.Owner, action));
        Assert.Equal(member, BoardPermissions.Allows(BoardRole.Member, action));
        Assert.False(BoardPermissions.Allows(BoardRole.None, action));
    }

    [Fact]
    public void Every_action_is_in_the_table_above() => Assert.Equal(9, Enum.GetValues<BoardAction>().Length);
}
