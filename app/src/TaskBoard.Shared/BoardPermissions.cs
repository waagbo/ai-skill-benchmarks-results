namespace TaskBoard.Shared;

public enum BoardRole { None, Member, Owner }

public enum BoardAction
{
    ViewBoard,
    EditLists,
    EditCards,
    RestoreCards,
    RemoveList,
    EditLabels,
    ViewMembers,
    ManageMembers,
    DeleteBoard,
}

/// <summary>The roles table in SPEC.md.</summary>
public static class BoardPermissions
{
    public static bool Allows(BoardRole role, BoardAction action) => role switch
    {
        BoardRole.Owner => true,
        BoardRole.Member => action is not (BoardAction.ManageMembers or BoardAction.DeleteBoard),
        _ => false,
    };
}
