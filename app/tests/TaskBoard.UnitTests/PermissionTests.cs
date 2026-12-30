using TaskBoard.Contracts;
using TaskBoard.Web.Domain;

namespace TaskBoard.UnitTests;

public sealed class PermissionTests
{
    [Theory]
    [InlineData(BoardRole.Owner, true)]
    [InlineData(BoardRole.Member, false)]
    public void Only_the_owner_manages_members_and_deletes_the_board(BoardRole role, bool allowed)
    {
        Assert.Equal(allowed, BoardPermissions.CanManageMembers(role));
        Assert.Equal(allowed, BoardPermissions.CanDeleteBoard(role));
    }

    [Theory]
    [InlineData(BoardRole.Owner, false)]
    [InlineData(BoardRole.Member, true)]
    public void The_owner_cannot_be_removed(BoardRole target, bool removable) =>
        Assert.Equal(removable, BoardPermissions.CanBeRemoved(target));
}
