namespace TaskBoard.Web.Features.Comments;

internal static class CommentEndpoints
{
    public static void MapComments(this RouteGroupBuilder api)
    {
        api.MapGet("/cards/{cardId:guid}/comments", ListComments.HandleAsync);
        api.MapPost("/cards/{cardId:guid}/comments", AddComment.HandleAsync);
        api.MapDelete("/comments/{commentId:guid}", DeleteComment.HandleAsync);
    }
}
