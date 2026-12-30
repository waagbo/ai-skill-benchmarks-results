using TaskBoard.Contracts;

namespace TaskBoard.Client.State;

/// <summary>Which controls to show. The server decides what is allowed, whatever the screen offers.</summary>
public static class Permissions
{
    public static bool CanEdit(this BoardDetail board) => board.Role is BoardRole.Owner or BoardRole.Editor;
}
