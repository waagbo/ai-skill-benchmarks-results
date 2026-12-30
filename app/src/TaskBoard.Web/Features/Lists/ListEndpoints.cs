namespace TaskBoard.Web.Features.Lists;

internal static class ListEndpoints
{
    public static void MapLists(this RouteGroupBuilder api)
    {
        api.MapPost("/boards/{boardId:guid}/lists", AddList.HandleAsync);
        api.MapPut("/lists/{listId:guid}", RenameList.HandleAsync);
        api.MapPost("/lists/{listId:guid}/move", MoveList.HandleAsync);
        api.MapDelete("/lists/{listId:guid}", RemoveList.HandleAsync);
    }
}
