namespace TaskBoard.Web.Features.Labels;

internal static class LabelEndpoints
{
    public static void MapLabels(this RouteGroupBuilder api)
    {
        api.MapPost("/boards/{boardId:guid}/labels", CreateLabel.HandleAsync);
        api.MapPut("/labels/{labelId:guid}", RenameLabel.HandleAsync);
    }
}
