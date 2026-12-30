using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Labels;

public static class LabelEndpoints
{
    private const string NameRule = "Enter a name of 1 to 100 characters.";
    private const string TakenMessage = "There is already a label with that name.";

    /// <param name="board">The group behind the membership check.</param>
    public static void MapLabels(this RouteGroupBuilder board)
    {
        board.MapPost("/labels", CreateAsync);
        board.MapPut("/labels/{labelId:guid}", RenameAsync);
    }

    private static async Task<IResult> CreateAsync(
        Guid boardId, CreateLabelRequest request, AppDbContext db, CancellationToken ct)
    {
        if (!Text.TryClean(request.Name, Text.NameLength, out var name))
            return Refuse.Invalid(NameRule);
        if (!Enum.IsDefined(request.Color))
            return Refuse.Invalid("Choose one of the five colours.");

        var labels = await db.Labels.Where(l => l.BoardId == boardId).ToListAsync(ct);
        if (labels.Any(l => l.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            return Refuse.Invalid(TakenMessage);

        var label = new Label
        {
            Id = Guid.CreateVersion7(),
            BoardId = boardId,
            Name = name,
            Color = request.Color,
            Position = labels.Count,
        };
        db.Labels.Add(label);
        await db.SaveChangesAsync(ct);
        return Results.Ok(new LabelDto(label.Id, label.Name, label.Color));
    }

    private static async Task<IResult> RenameAsync(
        Guid boardId, Guid labelId, NameRequest request, AppDbContext db, CancellationToken ct)
    {
        var labels = await db.Labels.Where(l => l.BoardId == boardId).ToListAsync(ct);
        var label = labels.SingleOrDefault(l => l.Id == labelId);
        if (label is null)
            return Results.NotFound();
        if (!Text.TryClean(request.Name, Text.NameLength, out var name))
            return Refuse.Invalid(NameRule);
        if (labels.Any(l => l != label && l.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            return Refuse.Invalid(TakenMessage);

        label.Name = name;
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }
}
