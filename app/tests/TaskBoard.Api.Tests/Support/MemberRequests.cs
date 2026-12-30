using TaskBoard.Contracts.Boards;

namespace TaskBoard.Api.Tests.Support;

public static class MemberRequests
{
    public static Task<HttpResponseMessage> AddMemberAsync(this ApiSession session, Guid boardId, string? email) =>
        session.PostAsync($"/api/boards/{boardId}/members", new AddMemberRequest(email));

    public static Task<HttpResponseMessage> RemoveMemberAsync(this ApiSession session, Guid boardId, string userId) =>
        session.DeleteAsync($"/api/boards/{boardId}/members/{userId}");
}

public static class MemberLookups
{
    public static string UserId(this BoardDetails board, string name) => board.Members.Single(m => m.Name == name).UserId;
}
