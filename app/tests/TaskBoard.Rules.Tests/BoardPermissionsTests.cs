using TaskBoard.Shared.Rules;

namespace TaskBoard.Rules.Tests;

/// <summary>A User without a role on a Board is not a Member of it.</summary>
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
    public void Only_the_Owner_and_Editors_may_change_a_Board(BoardRole? role, bool may) =>
        Assert.Equal(may, BoardPermissions.CanChange(role));

    [Theory]
    [InlineData(BoardRole.Owner, true)]
    [InlineData(BoardRole.Editor, true)]
    [InlineData(BoardRole.Viewer, false)]
    [InlineData(null, false)]
    public void Only_the_Owner_and_Editors_may_write_Comments(BoardRole? role, bool may) =>
        Assert.Equal(may, BoardPermissions.CanComment(role));

    [Theory]
    [InlineData(BoardRole.Owner, true, true)]
    [InlineData(BoardRole.Owner, false, true)]
    [InlineData(BoardRole.Editor, true, true)]
    [InlineData(BoardRole.Editor, false, false)]
    [InlineData(BoardRole.Viewer, true, false)]
    [InlineData(BoardRole.Viewer, false, false)]
    [InlineData(null, true, false)]
    [InlineData(null, false, false)]
    public void The_Owner_may_delete_any_Comment_and_an_Editor_their_own(BoardRole? role, bool isAuthor, bool may)
    {
        var user = Guid.NewGuid();
        var author = isAuthor ? user : Guid.NewGuid();

        Assert.Equal(may, BoardPermissions.CanDeleteComment(role, user, author));
    }

    [Theory]
    [InlineData(BoardRole.Owner, true)]
    [InlineData(BoardRole.Editor, true)]
    [InlineData(BoardRole.Viewer, false)]
    public void Only_the_Owner_and_Editors_may_be_Assignees(BoardRole role, bool may) =>
        Assert.Equal(may, BoardPermissions.CanBeAssignee(role));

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
    [InlineData(BoardRole.Owner, false)]
    [InlineData(BoardRole.Editor, true)]
    [InlineData(BoardRole.Viewer, true)]
    public void The_Owner_cannot_be_removed(BoardRole role, bool may) =>
        Assert.Equal(may, BoardPermissions.CanBeRemoved(role));

    /// <summary>So a Board's Owner stays, and it gets no second one.</summary>
    [Theory]
    [InlineData(BoardRole.Owner, false)]
    [InlineData(BoardRole.Editor, true)]
    [InlineData(BoardRole.Viewer, true)]
    public void Only_Editor_and_Viewer_can_be_given_or_changed(BoardRole role, bool may) =>
        Assert.Equal(may, BoardPermissions.CanBeChosen(role));
}
