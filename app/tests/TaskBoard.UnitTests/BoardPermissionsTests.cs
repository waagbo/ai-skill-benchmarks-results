using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public sealed class BoardPermissionsTests
{
    [Fact]
    public void Only_the_owner_manages_members_and_deletes_the_board()
    {
        Assert.True(BoardPermissions.CanManageMembers(BoardRole.Owner));
        Assert.True(BoardPermissions.CanDeleteBoard(BoardRole.Owner));
        Assert.False(BoardPermissions.CanManageMembers(BoardRole.Member));
        Assert.False(BoardPermissions.CanDeleteBoard(BoardRole.Member));
    }
}

public sealed class MemberRemovalTests
{
    [Fact]
    public void The_owner_cannot_be_removed()
    {
        Assert.False(TaskBoard.Shared.BoardPermissions.CanBeRemoved(TaskBoard.Shared.BoardRole.Owner));
        Assert.True(TaskBoard.Shared.BoardPermissions.CanBeRemoved(TaskBoard.Shared.BoardRole.Member));
    }
}
