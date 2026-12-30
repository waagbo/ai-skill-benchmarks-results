namespace TaskBoard.Rules.Boards;

/// <summary>What a Member is on a Board.</summary>
public enum BoardRole
{
    Member,
    Owner,
}

public enum BoardAction
{
    /// <summary>See the Board and change its Lists, Cards and Labels.</summary>
    Use,

    /// <summary>Add and remove Members, and delete the Board.</summary>
    Manage,
}

public enum BoardAccessResult
{
    Allowed,

    /// <summary>Answered as if the Board did not exist.</summary>
    NotFound,

    Forbidden,
}

public static class BoardAccess
{
    /// <param name="role">Null for a User who is not a Member.</param>
    public static BoardAccessResult Check(BoardRole? role, BoardAction action) => role switch
    {
        null => BoardAccessResult.NotFound,
        BoardRole.Owner => BoardAccessResult.Allowed,
        _ => action == BoardAction.Use ? BoardAccessResult.Allowed : BoardAccessResult.Forbidden,
    };

    /// <summary>A Board keeps its Owner: they cannot be removed, not even by themselves.</summary>
    public static bool CanBeRemoved(BoardRole role) => role != BoardRole.Owner;
}
