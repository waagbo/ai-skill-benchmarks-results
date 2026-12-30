namespace TaskBoard.Web.Features.Boards;

internal static class BoardEndpoints
{
    public static void MapBoards(this RouteGroupBuilder api)
    {
        api.MapGet("/boards", ListBoards.HandleAsync);
        api.MapPost("/boards", CreateBoard.HandleAsync);
        api.MapGet("/boards/{boardId:guid}", GetBoard.HandleAsync);
        api.MapGet("/boards/{boardId:guid}/revision", GetRevision.HandleAsync);
        api.MapDelete("/boards/{boardId:guid}", DeleteBoard.HandleAsync);
    }
}
