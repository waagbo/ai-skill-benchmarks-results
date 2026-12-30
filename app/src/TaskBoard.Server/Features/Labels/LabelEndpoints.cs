using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Shared.Labels;

namespace TaskBoard.Server.Features.Labels;

/// <summary>The Board's Labels. They can be added and renamed, not removed or recoloured.</summary>
public static class LabelEndpoints
{
    public static void MapLabelEndpoints(this IEndpointRouteBuilder routes)
    {
        var labels = routes.MapBoardGroup().MapGroup("/labels");
        labels.MapPost("", AddLabel);
        labels.MapPut("/{labelId:guid}/name", RenameLabel);
    }

    private static async Task<IResult> AddLabel(Guid boardId, AddLabelRequest request, AppDbContext db)
    {
        if (LabelName.Error(request.Name) is { } error)
            return Refused("name", error);
        if (!Enum.IsDefined(request.Color))
            return Refused("color", "Choose one of the colours.");

        await using var transaction = await db.Database.BeginTransactionAsync();
        var labels = await LockedLabelsAsync(db, boardId);
        var name = request.Name.Trim();
        if (IsTaken(labels, name))
            return Taken();

        var label = new Label { Id = Guid.CreateVersion7(), BoardId = boardId, Name = name, Color = request.Color };
        db.Add(label);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.Created((string?)null, new LabelInfo(label.Id, label.Name, label.Color));
    }

    private static async Task<IResult> RenameLabel(Guid boardId, Guid labelId, RenameLabelRequest request, AppDbContext db)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var labels = await LockedLabelsAsync(db, boardId);
        if (labels.SingleOrDefault(l => l.Id == labelId) is not { } label)
            return Results.NotFound();
        if (LabelName.Error(request.Name) is { } error)
            return Refused("name", error);
        var name = request.Name.Trim();
        if (IsTaken(labels.Where(l => l != label), name))
            return Taken();

        label.Name = name;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.NoContent();
    }

    private static bool IsTaken(IEnumerable<Label> labels, string name) =>
        labels.Any(l => string.Equals(l.Name, name, StringComparison.OrdinalIgnoreCase));

    private static IResult Taken() => Refused("name", "This board already has a label with that name.");

    private static IResult Refused(string field, string message) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });

    /// <summary>
    /// The Labels of the Board. Until the transaction ends, other requests that add or rename a Label of
    /// this Board wait here, so that no two Labels get the same name.
    /// </summary>
    private static async Task<List<Label>> LockedLabelsAsync(AppDbContext db, Guid boardId)
    {
        await db.LockBoardAsync(boardId);
        return await db.Set<Label>().Where(l => l.BoardId == boardId).ToListAsync();
    }
}
