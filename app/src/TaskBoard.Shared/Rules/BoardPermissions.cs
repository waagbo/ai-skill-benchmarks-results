namespace TaskBoard.Shared.Rules;

/// <summary>What a Member is on a Board. A Board has exactly one Owner.</summary>
public enum BoardRole
{
    Viewer,
    Editor,
    Owner,
}

/// <summary>What each role may do on a Board. A User with no role on it (null) is not a Member.</summary>
public static class BoardPermissions
{
    public static bool CanSee(BoardRole? role) => role is not null;

    /// <summary>Everything on the Board that the other rules here do not keep for the Owner.</summary>
    public static bool CanChange(BoardRole? role) => role is BoardRole.Owner or BoardRole.Editor;

    public static bool CanBeAssigned(BoardRole? role) => role is BoardRole.Owner or BoardRole.Editor;

    public static bool CanDelete(BoardRole? role) => role == BoardRole.Owner;

    /// <summary>The Owner may delete any Comment on the Board, an Editor the ones they wrote themselves.</summary>
    public static bool CanDeleteComment(BoardRole? role, bool isAuthor) =>
        role == BoardRole.Owner || (role == BoardRole.Editor && isAuthor);

    public static bool CanManageMembers(BoardRole? role) => role == BoardRole.Owner;

    /// <summary>Whether a Member with this role can be taken off the Board: it always keeps its Owner.</summary>
    public static bool CanBeRemoved(BoardRole role) => role != BoardRole.Owner;

    /// <summary>Whether a Member with this role can be given another: the Owner stays the Owner.</summary>
    public static bool CanHaveRoleChanged(BoardRole role) => role != BoardRole.Owner;

    /// <summary>Whether this is a role to add a Member with, or to change one to: nobody is made Owner.</summary>
    public static bool CanBeGiven(BoardRole role) => role is BoardRole.Editor or BoardRole.Viewer;
}
