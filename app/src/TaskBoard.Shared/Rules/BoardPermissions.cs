namespace TaskBoard.Shared.Rules;

/// <summary>What a Member is on a Board. A Board has exactly one Owner.</summary>
public enum BoardRole
{
    Member,
    Owner,
}

/// <summary>What each role may do on a Board. A User with no role on it (null) is not a Member.</summary>
public static class BoardPermissions
{
    /// <summary>Everything on the Board that the other rules here do not keep for the Owner.</summary>
    public static bool CanSeeAndChange(BoardRole? role) => role is not null;

    public static bool CanDelete(BoardRole? role) => role == BoardRole.Owner;

    public static bool CanManageMembers(BoardRole? role) => role == BoardRole.Owner;

    /// <summary>Whether a Member with this role can be taken off the Board: it always keeps its Owner.</summary>
    public static bool CanBeRemoved(BoardRole role) => role != BoardRole.Owner;
}
