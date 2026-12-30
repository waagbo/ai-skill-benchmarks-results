namespace TaskBoard.Rules;

/// <summary>
/// What each role may do on a Board. Whatever is not listed here, every Member may do. The server enforces these;
/// the client uses them to offer only what will be accepted.
/// </summary>
public static class RolePermissions
{
    /// <summary>Add and remove Members.</summary>
    public static bool MayManageMembers(this BoardRole role) => role == BoardRole.Owner;

    public static bool MayDeleteBoard(this BoardRole role) => role == BoardRole.Owner;

    /// <summary>Whether a Member with this role can be removed. A Board never loses its Owner.</summary>
    public static bool MayBeRemoved(this BoardRole role) => role != BoardRole.Owner;
}
