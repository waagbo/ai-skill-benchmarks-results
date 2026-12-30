using TaskBoard.Shared.Rules;

namespace TaskBoard.Rules.Tests;

public sealed class BoardPermissionsTests
{
    [Theory]
    [InlineData(BoardRole.Owner, true)]
    [InlineData(BoardRole.Editor, true)]
    [InlineData(BoardRole.Viewer, true)]
    [InlineData(null, false)]
    public void Only_Members_may_see_a_Board(BoardRole? role, bool may) =>
        Assert.Equal(may, BoardPermissions.CanSee(role));

    [Theory]
    [InlineData(BoardRole.Owner, true)]
    [InlineData(BoardRole.Editor, true)]
    [InlineData(BoardRole.Viewer, false)]
    [InlineData(null, false)]
    public void The_Owner_and_Editors_may_change_a_Board(BoardRole? role, bool may) =>
        Assert.Equal(may, BoardPermissions.CanChange(role));

    [Theory]
    [InlineData(BoardRole.Owner, true)]
    [InlineData(BoardRole.Editor, true)]
    [InlineData(BoardRole.Viewer, false)]
    [InlineData(null, false)]
    public void The_Owner_and_Editors_may_be_Assignees(BoardRole? role, bool may) =>
        Assert.Equal(may, BoardPermissions.CanBeAssigned(role));

    [Theory]
    [InlineData(BoardRole.Owner, true)]
    [InlineData(BoardRole.Editor, false)]
    [InlineData(BoardRole.Viewer, false)]
    [InlineData(null, false)]
    public void Only_the_Owner_may_delete_a_Board(BoardRole? role, bool may) =>
        Assert.Equal(may, BoardPermissions.CanDelete(role));

    [Theory]
    [InlineData(BoardRole.Owner, true)]
    [InlineData(BoardRole.Editor, false)]
    [InlineData(BoardRole.Viewer, false)]
    [InlineData(null, false)]
    public void Only_the_Owner_may_manage_Members(BoardRole? role, bool may) =>
        Assert.Equal(may, BoardPermissions.CanManageMembers(role));

    [Theory]
    [InlineData(BoardRole.Owner, true, true)]
    [InlineData(BoardRole.Owner, false, true)]
    [InlineData(BoardRole.Editor, true, true)]
    [InlineData(BoardRole.Editor, false, false)]
    [InlineData(BoardRole.Viewer, true, false)]
    [InlineData(BoardRole.Viewer, false, false)]
    [InlineData(null, true, false)]
    public void The_Owner_may_delete_any_Comment_and_an_Editor_their_own(BoardRole? role, bool isAuthor, bool may) =>
        Assert.Equal(may, BoardPermissions.CanDeleteComment(role, isAuthor));

    [Theory]
    [InlineData(BoardRole.Owner, false)]
    [InlineData(BoardRole.Editor, true)]
    [InlineData(BoardRole.Viewer, true)]
    public void The_Owner_cannot_be_removed(BoardRole role, bool may) =>
        Assert.Equal(may, BoardPermissions.CanBeRemoved(role));

    [Theory]
    [InlineData(BoardRole.Owner, false)]
    [InlineData(BoardRole.Editor, true)]
    [InlineData(BoardRole.Viewer, true)]
    public void The_Owners_role_cannot_change(BoardRole role, bool may) =>
        Assert.Equal(may, BoardPermissions.CanHaveRoleChanged(role));

    [Theory]
    [InlineData(BoardRole.Owner, false)]
    [InlineData(BoardRole.Editor, true)]
    [InlineData(BoardRole.Viewer, true)]
    [InlineData((BoardRole)99, false)]
    public void A_Member_can_be_made_an_Editor_or_a_Viewer_and_never_Owner(BoardRole role, bool may) =>
        Assert.Equal(may, BoardPermissions.CanBeGiven(role));
}
