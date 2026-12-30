using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Auth;
using TaskBoard.Web.Features.Boards;

namespace TaskBoard.Web.Features.Labels;

internal static class LabelEndpoints
{
    public static void MapLabels(this IEndpointRouteBuilder api)
    {
        api.MapPost("/boards/{boardId:guid}/labels", AddAsync);
        api.MapPut("/labels/{labelId:guid}", RenameAsync);
    }

    private static async Task<Results<Created<LabelDto>, NotFound, ProblemHttpResult>> AddAsync(
        Guid boardId, AddLabelRequest request, ClaimsPrincipal user, BoardDbContext db,
        CancellationToken cancellationToken)
    {
        await using var board = await db.LockBoardAsync(boardId, user.Id(), cancellationToken);
        if (board is null)
        {
            return TypedResults.NotFound();
        }

        if (!Enum.IsDefined(request.Color))
        {
            return Problems.Invalid("Choose one of the five colours.");
        }

        var labels = await db.Labels.Where(l => l.BoardId == boardId).ToListAsync(cancellationToken);
        if (LabelRules.Check(request.Name, labels, renaming: null) is { } error)
        {
            return Refuse(request.Name, error);
        }

        var name = request.Name.Trim();
        var label = new Label
        {
            BoardId = boardId,
            Name = name,
            NormalizedName = LabelRules.Normalize(name),
            Color = request.Color,
        };
        db.Labels.Add(label);
        await db.SaveChangesAsync(cancellationToken);
        await board.CommitAsync(cancellationToken);

        return TypedResults.Created($"/api/labels/{label.Id}", new LabelDto(label.Id, label.Name, label.Color));
    }

    // Last write wins: a rename carries no version.
    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> RenameAsync(
        Guid labelId, RenameLabelRequest request, ClaimsPrincipal user, BoardDbContext db,
        CancellationToken cancellationToken)
    {
        var boardId = await db.Labels.Where(l => l.Id == labelId).Select(l => (Guid?)l.BoardId)
            .SingleOrDefaultAsync(cancellationToken);
        if (boardId is null)
        {
            return TypedResults.NotFound();
        }

        await using var board = await db.LockBoardAsync(boardId.Value, user.Id(), cancellationToken);
        if (board is null)
        {
            return TypedResults.NotFound();
        }

        var labels = await db.Labels.Where(l => l.BoardId == boardId).ToListAsync(cancellationToken);
        if (LabelRules.Check(request.Name, labels, renaming: labelId) is { } error)
        {
            return Refuse(request.Name, error);
        }

        var label = labels.Single(l => l.Id == labelId);
        label.Name = request.Name.Trim();
        label.NormalizedName = LabelRules.Normalize(label.Name);
        await db.SaveChangesAsync(cancellationToken);
        await board.CommitAsync(cancellationToken);

        return TypedResults.NoContent();
    }

    /// <summary>A name that is well formed but taken is a conflict; anything else is invalid input.</summary>
    private static ProblemHttpResult Refuse(string? name, string error) =>
        TextRules.Clean(name, Limits.LabelName) is null ? Problems.Invalid(error) : Problems.Conflict(error);
}
