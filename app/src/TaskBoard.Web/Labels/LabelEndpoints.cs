using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskBoard.Shared;
using TaskBoard.Web.Boards;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Labels;

/// <summary>A board's labels. Changes apply at once and are not changes to the cards that carry them.</summary>
internal static class LabelEndpoints
{
    private const string NameTaken = "This board already has a label with that name.";

    private static readonly string NameRule = $"A label needs a name of at most {TextLimits.LabelName} characters.";

    public static void MapLabels(this IEndpointRouteBuilder api)
    {
        var labels = api.MapGroup("/boards/{boardId:guid}/labels");
        labels.MapPost("", AddAsync);
        labels.MapPut("/{labelId:guid}", RenameAsync);
    }

    private static async Task<Results<Created<LabelDto>, NotFound, ProblemHttpResult>> AddAsync(
        Guid boardId, CreateLabelRequest request, ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
    {
        if (!await db.IsMemberAsync(boardId, user.GetUserId(), ct))
            return TypedResults.NotFound();
        if (TextRules.Required(request.Name, TextLimits.LabelName) is not { } name)
            return Problems.Invalid(NameRule);
        if (!Enum.IsDefined(request.Color))
            return Problems.Invalid("Choose one of the label colours.");

        await using var transaction = await db.LockForMemberAsync(boardId, user.GetUserId(), ct);
        if (transaction is null)
            return TypedResults.NotFound();
        var positions = await db.Labels.Where(l => l.BoardId == boardId).Select(l => l.Position).ToListAsync(ct);
        var label = new Label
        {
            Id = Guid.CreateVersion7(),
            BoardId = boardId,
            Name = name,
            Color = request.Color,
            Position = Ordering.NextPosition(positions),
        };
        label.Rename(name);
        db.Labels.Add(label);

        if (!await db.TrySaveNameAsync(ct))
            return Problems.Conflict(NameTaken);

        await transaction.CommitAsync(ct);
        return TypedResults.Created($"/api/boards/{boardId}/labels/{label.Id}", new LabelDto(label.Id, label.Name, label.Color));
    }

    private static async Task<Results<Ok<LabelDto>, NotFound, ProblemHttpResult>> RenameAsync(
        Guid boardId, Guid labelId, RenameLabelRequest request, ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
    {
        if (!await db.IsMemberAsync(boardId, user.GetUserId(), ct))
            return TypedResults.NotFound();
        // Read under the lock: a rename writes only what differs from what it read.
        await using var transaction = await db.LockForMemberAsync(boardId, user.GetUserId(), ct);
        if (transaction is null)
            return TypedResults.NotFound();
        var label = await db.Labels.SingleOrDefaultAsync(l => l.Id == labelId && l.BoardId == boardId, ct);
        if (label is null)
            return TypedResults.NotFound();
        if (TextRules.Required(request.Name, TextLimits.LabelName) is not { } name)
            return Problems.Invalid(NameRule);

        label.Rename(name);
        if (!await db.TrySaveNameAsync(ct))
            return Problems.Conflict(NameTaken);

        await transaction.CommitAsync(ct);
        return TypedResults.Ok(new LabelDto(label.Id, label.Name, label.Color));
    }

    /// <summary>The unique index decides whether a name is free, so that two requests cannot both take it.</summary>
    private static async Task<bool> TrySaveNameAsync(this BoardDbContext db, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return false;
        }
    }
}
