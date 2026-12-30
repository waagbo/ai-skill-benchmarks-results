namespace TaskBoard.Web.Features.Members;

internal static class MemberEndpoints
{
    public static void MapMembers(this RouteGroupBuilder api)
    {
        api.MapPost("/boards/{boardId:guid}/members", AddMember.HandleAsync);
        api.MapDelete("/boards/{boardId:guid}/members/{userId:guid}", RemoveMember.HandleAsync);
    }
}
