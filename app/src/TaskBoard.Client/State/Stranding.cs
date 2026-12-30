using TaskBoard.Contracts;

namespace TaskBoard.Client.State;

/// <summary>When typed text can no longer be sent. It is then kept on screen rather than lost with its form.</summary>
public static class Stranding
{
    public const string ViewOnly = "You can now only view this board.";
    public const string ListRemoved = "The list has been removed.";

    /// <summary>
    /// Why a form of the board cannot send on the <paramref name="next"/> board (null: the board is no
    /// longer available), or null if it still can.
    /// </summary>
    public static string? Why(BoardDetail? next, Guid? list) =>
        next is null ? ErrorMessages.Gone
        : !next.CanEdit() ? ViewOnly
        : list is { } id && next.Lists.All(l => l.Id != id) ? ListRemoved
        : null;
}
