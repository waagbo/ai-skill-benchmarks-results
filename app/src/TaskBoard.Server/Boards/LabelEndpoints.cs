using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Boards;

public static class LabelEndpoints
{
    public static void MapLabelEndpoints(this RouteGroupBuilder board)
    {
        board.MapPost("/labels", AddAsync);
        board.MapPut("/labels/{labelId:guid}", RenameAsync);
    }

    private static Task<IResult> AddAsync(Guid boardId, CreateLabelRequest request, AppDbContext db) =>
        db.ChangeBoardAsync(boardId, async () =>
        {
            if (Validation.CheckText(request.Name, Limits.LabelName, "name", "a name for the label", out var name) is { } invalid)
            {
                return invalid;
            }

            if (!Enum.IsDefined(request.Colour))
            {
                return Validation.Invalid("colour", "Choose one of the label colours.");
            }

            if (await NameTakenAsync(db, boardId, name, except: null))
            {
                return Validation.Invalid("name", "The board already has a label with that name.");
            }

            if (await db.Labels.CountAsync(l => l.BoardId == boardId) >= Limits.LabelsPerBoard)
            {
                return Validation.Invalid("name", $"A board holds at most {Limits.LabelsPerBoard} labels.");
            }

            var label = new Label { Id = Guid.CreateVersion7(), BoardId = boardId, Colour = request.Colour };
            label.Rename(name);
            db.Labels.Add(label);
            await db.SaveChangesAsync();
            return Results.Ok(new LabelDto(label.Id, label.Name, label.Colour));
        });

    private static Task<IResult> RenameAsync(Guid boardId, Guid labelId, NameRequest request, AppDbContext db) =>
        db.ChangeBoardAsync(boardId, async () =>
        {
            if (Validation.CheckText(request.Name, Limits.LabelName, "name", "a name for the label", out var name) is { } invalid)
            {
                return invalid;
            }

            var label = await db.Labels.SingleOrDefaultAsync(l => l.Id == labelId && l.BoardId == boardId);
            if (label is null)
            {
                return Results.NotFound();
            }

            if (await NameTakenAsync(db, boardId, name, except: labelId))
            {
                return Validation.Invalid("name", "The board already has a label with that name.");
            }

            label.Rename(name);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

    // Labels are told apart by their names, so two on a board cannot share one.
    private static Task<bool> NameTakenAsync(AppDbContext db, Guid boardId, string name, Guid? except)
    {
        var normalized = name.ToUpperInvariant();
        return db.Labels.AnyAsync(l => l.BoardId == boardId && l.NormalizedName == normalized && l.Id != except);
    }
}
