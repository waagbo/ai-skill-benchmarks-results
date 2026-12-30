using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Server.Api;

/// <summary>
/// The Labels of a Board, which every Member reads with the Board. Changing them changes no Card: which Labels a Card
/// has is saved with the Card.
/// </summary>
public sealed class LabelEndpoints : IApiArea
{
    public void Map(RouteGroupBuilder api)
    {
        var labels = api.MapBoard().MapGroup("/labels");
        labels.MapPost("", AddLabel);
        labels.MapPut("/{labelId:guid}", RenameLabel);
    }

    private static async Task<IResult> AddLabel(Guid boardId, AddLabelRequest request, AppDbContext db)
    {
        var (name, refused) = Names.Check(request.Name, LabelDto.NameMaxLength, "Label");
        if (refused is not null)
            return refused;
        if (!Enum.IsDefined(request.Color))
            return Refuse.BadRequest("That is not one of the label colours.");

        if (LabelNames.IsTaken(name, await db.LabelsOf(boardId).Select(l => l.Name).ToListAsync()))
            return NameTaken();

        var label = new Label { BoardId = boardId, Name = name, Color = request.Color };
        db.Labels.Add(label);
        return await SaveNameAsync(db)
            ?? Results.Created((string?)null, new LabelDto(label.Id, label.Name, label.Color));
    }

    private static async Task<IResult> RenameLabel(
        Guid boardId, Guid labelId, RenameLabelRequest request, AppDbContext db)
    {
        var (name, refused) = Names.Check(request.Name, LabelDto.NameMaxLength, "Label");
        if (refused is not null)
            return refused;

        var labels = await db.LabelsOf(boardId).ToListAsync();
        var label = labels.SingleOrDefault(l => l.Id == labelId);
        if (label is null)
            return Results.NotFound();
        if (LabelNames.IsTaken(name, labels.Where(l => l != label).Select(l => l.Name)))
            return NameTaken();

        label.Name = name;
        return await SaveNameAsync(db) ?? Results.NoContent();
    }

    /// <summary>Null once saved. A refusal when another request has taken the name meanwhile.</summary>
    private static async Task<IResult?> SaveNameAsync(AppDbContext db)
    {
        try
        {
            await db.SaveChangesAsync();
            return null;
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation())
        {
            return NameTaken();
        }
    }

    private static IResult NameTaken() => Refuse.Conflict("This board already has a label with that name.");
}
