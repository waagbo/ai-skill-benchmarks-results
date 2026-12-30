using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

using TaskBoard.Shared;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Boards;

namespace TaskBoard.Web.Features.Labels;

public static class LabelEndpoints
{
    public static void MapLabelEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapPost("/boards/{boardId:guid}/labels", AddAsync);
        api.MapPut("/labels/{labelId:guid}", RenameAsync);
    }

    private static async Task<Results<Ok<CreatedDto>, NotFound, ValidationProblem, ProblemHttpResult>> AddAsync(
        Guid boardId, LabelRequest request, BoardAccess access, AppDbContext db, CancellationToken ct)
    {
        if (await access.RoleAsync(boardId, ct) is null)
        {
            return TypedResults.NotFound();
        }

        if (Invalid(request) is { } error)
        {
            return Validation.Problem(error);
        }

        var label = Label.Create(request.Name.Trim(), request.Color);
        label.BoardId = boardId;
        await using var transaction = await db.LockBoardAsync(access, boardId, ct);
        if (transaction is null)
        {
            return TypedResults.NotFound();
        }

        if (await db.Set<Label>().AnyAsync(l => l.BoardId == boardId && l.NormalizedName == label.NormalizedName, ct))
        {
            return Taken();
        }

        db.Set<Label>().Add(label);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.Ok(new CreatedDto(label.Id));
    }

    private static async Task<Results<NoContent, NotFound, ValidationProblem, ProblemHttpResult>> RenameAsync(
        Guid labelId, LabelRequest request, BoardAccess access, AppDbContext db, CancellationToken ct)
    {
        var boardId = await db.Set<Label>()
            .Where(label => label.Id == labelId && access.Boards.Any(board => board.Id == label.BoardId))
            .Select(label => (Guid?)label.BoardId)
            .SingleOrDefaultAsync(ct);
        if (boardId is not { } id)
        {
            return TypedResults.NotFound();
        }

        if (Invalid(request) is { } error)
        {
            return Validation.Problem(error);
        }

        await using var transaction = await db.LockBoardAsync(access, id, ct);
        if (transaction is null)
        {
            return TypedResults.NotFound();
        }

        var name = request.Name.Trim();
        var normalized = name.ToUpperInvariant();
        if (await db.Set<Label>().AnyAsync(l => l.BoardId == id && l.Id != labelId && l.NormalizedName == normalized, ct))
        {
            return Taken();
        }

        var label = await db.Set<Label>().SingleAsync(l => l.Id == labelId, ct);
        (label.Name, label.NormalizedName, label.Color) = (name, normalized, request.Color);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }

    private static string? Invalid(LabelRequest request) =>
        TextRules.Required(request.Name, "Label name", TextRules.LabelName)
        ?? (Enum.IsDefined(request.Color) ? null : "Pick one of the five colours.");

    private static ProblemHttpResult Taken() =>
        TypedResults.Problem("This board already has a label with that name.", statusCode: StatusCodes.Status409Conflict);
}
