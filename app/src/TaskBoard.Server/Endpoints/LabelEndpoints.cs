using Microsoft.EntityFrameworkCore;
using TaskBoard.Data;
using TaskBoard.Data.Entities;
using TaskBoard.Shared;

namespace TaskBoard.Server.Endpoints;

internal static class LabelEndpoints
{
    public static void MapLabelEndpoints(this RouteGroupBuilder board)
    {
        board.MapPost("/labels", CreateLabelAsync);
        board.MapPut("/labels/{labelId:guid}", RenameLabelAsync);
    }

    private static async Task<IResult> CreateLabelAsync(
        Guid boardId,
        CreateLabelRequest request,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        if (await NameIsTakenAsync(db, boardId, name, except: null, cancellationToken))
        {
            return NameTaken();
        }

        var label = new Label { BoardId = boardId, Name = name, Color = request.Color!.Value };
        db.Labels.Add(label);
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Created((string?)null, new LabelInfo(label.Id, label.Name, label.Color));
    }

    private static async Task<IResult> RenameLabelAsync(
        Guid boardId,
        Guid labelId,
        RenameLabelRequest request,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var label = await db.Labels.SingleOrDefaultAsync(l => l.BoardId == boardId && l.Id == labelId, cancellationToken);
        if (label is null)
        {
            return TypedResults.NotFound();
        }

        var name = request.Name.Trim();
        if (await NameIsTakenAsync(db, boardId, name, except: labelId, cancellationToken))
        {
            return NameTaken();
        }

        label.Name = name;
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(new LabelInfo(label.Id, label.Name, label.Color));
    }

    // Names that differ in case only would leave colour to tell two labels apart.
    private static Task<bool> NameIsTakenAsync(
        TaskBoardDbContext db,
        Guid boardId,
        string name,
        Guid? except,
        CancellationToken cancellationToken) =>
        db.Labels.AnyAsync(
            l => l.BoardId == boardId && l.Id != except && l.Name.ToLower() == name.ToLower(),
            cancellationToken);

    private static IResult NameTaken() =>
        Problems.Conflict("Name in use", "The board already has a label with this name.");
}
