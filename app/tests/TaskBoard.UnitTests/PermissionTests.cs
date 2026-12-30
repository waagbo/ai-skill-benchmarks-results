using TaskBoard.Contracts;
using TaskBoard.Web.Domain;

namespace TaskBoard.UnitTests;

public sealed class PermissionTests
{
    [Theory]
    [InlineData(BoardRole.Owner, true)]
    [InlineData(BoardRole.Editor, false)]
    [InlineData(BoardRole.Viewer, false)]
    public void Only_the_owner_manages_members_and_deletes_the_board(BoardRole role, bool allowed)
    {
        Assert.Equal(allowed, BoardPermissions.CanManageMembers(role));
        Assert.Equal(allowed, BoardPermissions.CanDeleteBoard(role));
    }

    [Theory]
    [InlineData(BoardRole.Owner, true)]
    [InlineData(BoardRole.Editor, true)]
    [InlineData(BoardRole.Viewer, false)]
    public void Viewers_change_nothing(BoardRole role, bool allowed) =>
        Assert.Equal(allowed, BoardPermissions.CanEdit(role));

    [Theory]
    [InlineData(BoardRole.Owner, false)]
    [InlineData(BoardRole.Editor, true)]
    [InlineData(BoardRole.Viewer, true)]
    [InlineData((BoardRole)7, false)]
    public void Members_are_editors_or_viewers_and_the_owner_stays_owner(BoardRole role, bool assignable)
    {
        Assert.Equal(assignable, BoardPermissions.IsAssignable(role));
        Assert.Equal(role != BoardRole.Owner, BoardPermissions.CanChangeRole(role));
    }

    [Theory]
    [InlineData(BoardRole.Owner, true, true)]
    [InlineData(BoardRole.Owner, false, true)]
    [InlineData(BoardRole.Editor, true, true)]
    [InlineData(BoardRole.Editor, false, false)]
    [InlineData(BoardRole.Viewer, true, false)]
    [InlineData(BoardRole.Viewer, false, false)]
    public void People_delete_their_own_comments_and_the_owner_any_viewers_none(BoardRole role, bool own, bool allowed) =>
        Assert.Equal(allowed, BoardPermissions.CanDeleteComment(role, own));

    [Theory]
    [InlineData(BoardRole.Owner, false)]
    [InlineData(BoardRole.Editor, true)]
    [InlineData(BoardRole.Viewer, true)]
    public void The_owner_cannot_be_removed(BoardRole target, bool removable) =>
        Assert.Equal(removable, BoardPermissions.CanBeRemoved(target));
}
