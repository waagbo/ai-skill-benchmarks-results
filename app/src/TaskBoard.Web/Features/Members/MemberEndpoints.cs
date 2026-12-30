namespace TaskBoard.Web.Features.Members;

internal static class MemberEndpoints
{
    public const string ChooseRole = "Choose Editor or Viewer.";

    public static void MapMembers(this RouteGroupBuilder api)
    {
        api.MapPost("/boards/{boardId:guid}/members", AddMember.HandleAsync);
        api.MapPut("/boards/{boardId:guid}/members/{userId:guid}", ChangeRole.HandleAsync);
        api.MapDelete("/boards/{boardId:guid}/members/{userId:guid}", RemoveMember.HandleAsync);
    }
}
