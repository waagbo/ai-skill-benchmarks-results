using TaskBoard.Contracts;

namespace TaskBoard.Web.Domain;

/// <summary>Members can do everything except what is listed here.</summary>
public static class BoardPermissions
{
    public static bool CanManageMembers(BoardRole role) => role == BoardRole.Owner;

    public static bool CanDeleteBoard(BoardRole role) => role == BoardRole.Owner;

    public static bool CanBeRemoved(BoardRole role) => role != BoardRole.Owner;
}
