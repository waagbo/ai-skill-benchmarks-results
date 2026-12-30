using TaskBoard.Contracts;

namespace TaskBoard.Web.Domain;

/// <summary>Editors can do everything except what is the owner's; viewers only read.</summary>
public static class BoardPermissions
{
    public static bool CanEdit(BoardRole role) => role is BoardRole.Owner or BoardRole.Editor;

    /// <summary>People delete their own comments, the owner any; a viewer none, not even an old one of theirs.</summary>
    public static bool CanDeleteComment(BoardRole role, bool own) => CanEdit(role) && (own || role == BoardRole.Owner);

    public static bool CanManageMembers(BoardRole role) => role == BoardRole.Owner;

    public static bool CanDeleteBoard(BoardRole role) => role == BoardRole.Owner;

    /// <summary>The roles the owner can give out. A board has one owner, its creator.</summary>
    public static bool IsAssignable(BoardRole role) => role is BoardRole.Editor or BoardRole.Viewer;

    public static bool CanChangeRole(BoardRole role) => role != BoardRole.Owner;

    public static bool CanBeRemoved(BoardRole role) => role != BoardRole.Owner;
}
