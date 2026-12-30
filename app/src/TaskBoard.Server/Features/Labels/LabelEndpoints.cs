using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Server.Features.Labels;

public static class LabelEndpoints
{
    public static void MapLabels(this RouteGroupBuilder api)
    {
        api.MapPost("/boards/{boardId:guid}/labels", AddAsync);
        api.MapPut("/labels/{labelId:guid}", RenameAsync);
    }

    private static ValidationProblem InvalidName() => Validation.Problem(
        nameof(AddLabelRequest.Name), $"Enter a name of at most {Limits.LabelName} characters.");

    private static ValidationProblem NameTaken() => Validation.Problem(
        nameof(AddLabelRequest.Name), "The board already has a label with this name.");

    private static async Task<Results<Ok<LabelDto>, NotFound, ValidationProblem>> AddAsync(
        Guid boardId, AddLabelRequest request, BoardAccess access, AppDbContext db, CancellationToken ct)
    {
        if (TextRules.Required(request.Name, Limits.LabelName) is not { } name)
            return InvalidName();
        if (!Enum.IsDefined(request.Color))
            return Validation.Problem(nameof(request.Color), "Choose one of the five colours.");

        await using var transaction = await access.LockAsync(boardId, ct);
        if (!await access.Boards.AnyAsync(b => b.Id == boardId, ct))
            return TypedResults.NotFound();

        var normalized = name.ToUpperInvariant();
        if (await db.Labels.AnyAsync(l => l.BoardId == boardId && l.NormalizedName == normalized, ct))
            return NameTaken();

        var label = new Label { BoardId = boardId, Name = name, NormalizedName = normalized, Color = request.Color };
        db.Labels.Add(label);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.Ok(label.ToDto());
    }

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> RenameAsync(
        Guid labelId, RenameLabelRequest request, BoardAccess access, AppDbContext db, CancellationToken ct)
    {
        if (TextRules.Required(request.Name, Limits.LabelName) is not { } name)
            return InvalidName();

        var boardId = await db.Labels
            .Where(l => l.Id == labelId && access.Boards.Any(b => b.Id == l.BoardId))
            .Select(l => (Guid?)l.BoardId)
            .SingleOrDefaultAsync(ct);
        if (boardId is null)
            return TypedResults.NotFound();

        await using var transaction = await access.LockAsync(boardId.Value, ct);
        var label = await db.Labels.SingleAsync(l => l.Id == labelId, ct);
        var normalized = name.ToUpperInvariant();
        if (await db.Labels.AnyAsync(l => l.BoardId == boardId && l.Id != labelId && l.NormalizedName == normalized, ct))
            return NameTaken();

        (label.Name, label.NormalizedName) = (name, normalized);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}
