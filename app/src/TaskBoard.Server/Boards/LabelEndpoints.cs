using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Api;

namespace TaskBoard.Server.Boards;

/// <summary>
/// The labels of a board: created and renamed, never removed. A name is used once on each board, whatever
/// its case. That is checked in a change of the board's, so that two at once cannot both take a name.
/// </summary>
public static class LabelEndpoints
{
    /// <param name="board">The group of <see cref="BoardAccess.MapBoard"/>.</param>
    public static void MapLabelApi(this RouteGroupBuilder board)
    {
        var labels = board.MapGroup("/labels");

        labels.MapPost("", async (
            HttpContext context, NewLabelRequest request, IOptions<Limits> limits, AppDbContext db,
            CancellationToken cancel) =>
        {
            if (NewItem.RefuseWithoutId(request.Id) is { } noId)
            {
                return noId;
            }

            if (limits.Value.Accept(request.Name, "name", out var name) is { } refusal)
            {
                return refusal;
            }

            if (request.Color is not { } color || !Enum.IsDefined(color))
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status400BadRequest, detail: "Choose one of the five colours.");
            }

            var boardId = context.Membership().BoardId;
            return await BoardChange.ChangeAsync(db, boardId, async () =>
            {
                var storedOn = await db.Labels
                    .Where(l => l.Id == request.Id)
                    .Select(l => (Guid?)l.BoardId)
                    .SingleOrDefaultAsync(cancel);
                if (storedOn is not null)
                {
                    return NewItem.Again(request.Id, here: storedOn == boardId);
                }

                if (await IsTakenAsync(db, boardId, name, by: request.Id, cancel))
                {
                    return NameTaken();
                }

                db.Labels.Add(new Label { Id = request.Id, BoardId = boardId, Name = name, Color = color });
                return NewItem.Made(request.Id);
            }, cancel);
        });

        // The last rename stays: a name has no version.
        labels.MapPut("/{labelId:guid}", async (
            Guid labelId, HttpContext context, NameRequest request, IOptions<Limits> limits, AppDbContext db,
            CancellationToken cancel) =>
        {
            if (limits.Value.Accept(request.Name, "name", out var name) is { } refusal)
            {
                return refusal;
            }

            var boardId = context.Membership().BoardId;
            return await BoardChange.ChangeAsync(db, boardId, async () =>
            {
                var label = await db.Labels.SingleOrDefaultAsync(l => l.Id == labelId && l.BoardId == boardId, cancel);
                if (label is null)
                {
                    return Results.Problem(
                        statusCode: StatusCodes.Status404NotFound, detail: "This label is not on the board.");
                }

                if (await IsTakenAsync(db, boardId, name, by: labelId, cancel))
                {
                    return NameTaken();
                }

                label.Name = name;
                return Results.NoContent();
            }, cancel);
        });
    }

    // Whether another label of the board than the one asking has this name.
    private static Task<bool> IsTakenAsync(
        AppDbContext db, Guid boardId, string name, Guid by, CancellationToken cancel) =>
        db.Labels.AnyAsync(l => l.BoardId == boardId && l.Id != by && l.Name.ToLower() == name.ToLower(), cancel);

    private static IResult NameTaken() => Results.Problem(
        statusCode: StatusCodes.Status409Conflict, detail: "This board already has a label with this name.");
}
