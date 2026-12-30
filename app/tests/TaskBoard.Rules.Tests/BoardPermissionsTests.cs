using TaskBoard.Shared.Rules;

namespace TaskBoard.Rules.Tests;

/// <summary>A User without a role on a Board is not a Member of it.</summary>
public sealed class BoardPermissionsTests
{
    [Theory]
    [InlineData(BoardRole.Owner, true)]
    [InlineData(BoardRole.Member, true)]
    [InlineData(null, false)]
    public void Only_Members_may_see_and_change_a_Board(BoardRole? role, bool may) =>
        Assert.Equal(may, BoardPermissions.CanSeeAndChange(role));

    [Theory]
    [InlineData(BoardRole.Owner, true)]
    [InlineData(BoardRole.Member, false)]
    [InlineData(null, false)]
    public void Only_the_Owner_may_delete_a_Board(BoardRole? role, bool may) =>
        Assert.Equal(may, BoardPermissions.CanDelete(role));

    [Theory]
    [InlineData(BoardRole.Owner, true)]
    [InlineData(BoardRole.Member, false)]
    [InlineData(null, false)]
    public void Only_the_Owner_may_manage_Members(BoardRole? role, bool may) =>
        Assert.Equal(may, BoardPermissions.CanManageMembers(role));

    [Theory]
    [InlineData(BoardRole.Owner, false)]
    [InlineData(BoardRole.Member, true)]
    public void The_Owner_cannot_be_removed(BoardRole role, bool may) =>
        Assert.Equal(may, BoardPermissions.CanBeRemoved(role));
}
