namespace TaskBoard.Shared.Rules;

/// <summary>What a Member is on a Board. A Board has exactly one Owner.</summary>
public enum BoardRole
{
    // The first is what an unset value is, so it is the one that may do least.
    Viewer,
    Editor,
    Owner,
}

/// <summary>What each role may do on a Board. A User with no role on it (null) is not a Member.</summary>
public static class BoardPermissions
{
    /// <summary>Read everything on the Board.</summary>
    public static bool CanSee(BoardRole? role) => role is not null;

    /// <summary>Everything on the Board that the other rules here do not keep for the Owner.</summary>
    public static bool CanChange(BoardRole? role) => role is BoardRole.Owner or BoardRole.Editor;

    public static bool CanComment(BoardRole? role) => CanChange(role);

    /// <summary>
    /// The Owner may delete any Comment and an Editor their own. A Viewer may delete none, not even one they wrote
    /// while they were an Editor.
    /// </summary>
    public static bool CanDeleteComment(BoardRole? role, Guid userId, Guid authorId) =>
        role == BoardRole.Owner || (CanComment(role) && userId == authorId);

    public static bool CanBeAssignee(BoardRole role) => role is BoardRole.Owner or BoardRole.Editor;

    public static bool CanDelete(BoardRole? role) => role == BoardRole.Owner;

    public static bool CanManageMembers(BoardRole? role) => role == BoardRole.Owner;

    /// <summary>Whether a Member with this role can be taken off the Board: it always keeps its Owner.</summary>
    public static bool CanBeRemoved(BoardRole role) => role != BoardRole.Owner;

    /// <summary>
    /// Whether the role is one the Owner chooses between: a Member can be added with it, and one who has it can be
    /// given the other. Nobody becomes, or stops being, the Owner this way.
    /// </summary>
    public static bool CanBeChosen(BoardRole role) => role is BoardRole.Editor or BoardRole.Viewer;
}
