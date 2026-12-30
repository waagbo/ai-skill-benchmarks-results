namespace TaskBoard.Contracts;

public static partial class ApiRoutes
{
    /// <summary>
    /// The members of a board: POST adds one. They are read with the board. Clients use <see cref="MembersOf"/>.
    /// </summary>
    public const string Members = Boards + "/{boardId:guid}/members";

    /// <summary>One member: DELETE removes them. Clients use <see cref="MemberById"/>.</summary>
    public const string Member = Members + "/{userId:guid}";

    public static string MembersOf(Guid boardId) => $"{BoardById(boardId)}/members";

    public static string MemberById(Guid boardId, Guid userId) => $"{MembersOf(boardId)}/{userId}";
}
