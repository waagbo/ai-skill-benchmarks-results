using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Boards;

public static class LabelEndpoints
{
    public static void MapLabels(this RouteGroupBuilder board)
    {
        board.MapPost("/labels", Create);
        board.MapPut("/labels/{labelId:guid}", Rename);
    }

    private static async Task<IResult> Create(Guid boardId, CreateLabelRequest request, AppDbContext db, CancellationToken ct)
    {
        var name = Api.Required(request.Name, Limits.LabelName, "The label name", out var error);
        if (error is not null)
        {
            return error;
        }

        if (!Enum.IsDefined(request.Color))
        {
            return Api.Invalid("Choose one of the label colours.");
        }

        if (await NameIsTaken(db, boardId, name, exceptId: null, ct))
        {
            return Api.Invalid("The board already has a label with this name.");
        }

        var label = new Label { BoardId = boardId, Name = name, NormalizedName = Normalize(name), Color = request.Color };
        db.Labels.Add(label);
        await db.SaveChangesAsync(ct);
        return Results.Ok(new LabelDto(label.Id, label.Name, label.Color));
    }

    private static async Task<IResult> Rename(
        Guid boardId, Guid labelId, RenameLabelRequest request, AppDbContext db, CancellationToken ct)
    {
        var label = await db.Labels.SingleOrDefaultAsync(l => l.Id == labelId && l.BoardId == boardId, ct);
        if (label is null)
        {
            return Results.NotFound();
        }

        var name = Api.Required(request.Name, Limits.LabelName, "The label name", out var error);
        if (error is not null)
        {
            return error;
        }

        if (await NameIsTaken(db, boardId, name, labelId, ct))
        {
            return Api.Invalid("The board already has a label with this name.");
        }

        label.Name = name;
        label.NormalizedName = Normalize(name);
        await db.SaveChangesAsync(ct);
        return Results.Ok(new LabelDto(label.Id, label.Name, label.Color));
    }

    public static string Normalize(string name) => name.ToUpperInvariant();

    private static Task<bool> NameIsTaken(AppDbContext db, Guid boardId, string name, Guid? exceptId, CancellationToken ct)
    {
        var normalized = Normalize(name);
        return db.Labels.AnyAsync(l => l.BoardId == boardId && l.NormalizedName == normalized && l.Id != exceptId, ct);
    }
}
