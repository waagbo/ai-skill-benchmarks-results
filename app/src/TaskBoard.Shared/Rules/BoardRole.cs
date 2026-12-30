namespace TaskBoard.Shared.Rules;

/// <summary>What a member is on one board.</summary>
public enum BoardRole
{
    Member,
    Owner,
}

/// <summary>What a role may do. The server enforces it; a screen offers no more than that.</summary>
public static class BoardRoles
{
    /// <summary>Adding and removing members.</summary>
    public static bool MayManageMembers(this BoardRole role) => role == BoardRole.Owner;

    /// <summary>Deleting the board, for everyone on it.</summary>
    public static bool MayDeleteBoard(this BoardRole role) => role == BoardRole.Owner;

    /// <summary>A board keeps its Owner.</summary>
    public static bool MayBeRemoved(this BoardRole role) => role != BoardRole.Owner;
}
