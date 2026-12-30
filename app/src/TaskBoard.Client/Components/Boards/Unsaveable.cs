using TaskBoard.Shared.Contracts;

namespace TaskBoard.Client.Components.Boards;

/// <summary>Why a name being typed on the Board can no longer be saved, as said beside it.</summary>
public static class Unsaveable
{
    /// <summary>Null while it can be saved.</summary>
    /// <param name="list">The List the name belongs to, if it belongs to one.</param>
    public static string? Why(OpenBoard board, BoardListDto? list = null) =>
        list is not null && !board.HasList(list.Id)
            ? $"The list “{list.Name}” has been removed, so this cannot be saved. Copy what you want to keep."
        : !board.CanChange
            ? "You can now only view this board, so this cannot be saved. Copy what you want to keep."
        : null;
}
