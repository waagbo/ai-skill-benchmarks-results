using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts.Boards;
using TaskBoard.Domain;
using TaskBoard.Web.Data;
using TaskBoard.Web.Data.Entities;
using TaskBoard.Web.Infrastructure;

namespace TaskBoard.Web.Features.Labels;

/// <summary>Adding to and renaming a Board's Labels. They cannot be removed.</summary>
internal sealed class LabelEndpoints : IEndpointModule
{
    private static readonly UniqueName LabelName = new("label", Limits.LabelName);

    public void Map(ApiRoutes routes)
    {
        routes.Board.MapPost("/labels", Add);
        routes.Board.MapPut("/labels/{labelId:guid}", Rename);
    }

    private static async Task<IResult> Add(AddLabelRequest request, BoardMember member, AppDbContext db)
    {
        if (!LabelName.TryNormalize(request.Name, out var name, out var refusal))
        {
            return refusal;
        }

        if (request.Colour is not { } colour || !Enum.IsDefined(colour))
        {
            return Refusals.Invalid("colour", "A label takes one of the five colours.");
        }

        if (await IsTakenAsync(db, member.BoardId, name, except: null))
        {
            return LabelName.Taken(name);
        }

        var label = new Label { BoardId = member.BoardId, Name = name, Colour = colour };
        db.Labels.Add(label);
        return await LabelName.SaveAsync(db, name)
            ?? Results.Created((string?)null, new LabelDto(label.Id, label.Name, label.Colour));
    }

    private static async Task<IResult> Rename(Guid labelId, RenameLabelRequest request, BoardMember member, AppDbContext db)
    {
        if (!LabelName.TryNormalize(request.Name, out var name, out var refusal))
        {
            return refusal;
        }

        var label = await db.Labels.SingleOrDefaultAsync(l => l.Id == labelId && l.BoardId == member.BoardId);
        if (label is null)
        {
            return Results.NotFound();
        }

        if (await IsTakenAsync(db, member.BoardId, name, except: labelId))
        {
            return LabelName.Taken(name);
        }

        label.Name = name;
        return await LabelName.SaveAsync(db, name) ?? Results.NoContent();
    }

    private static Task<bool> IsTakenAsync(AppDbContext db, Guid boardId, string name, Guid? except) =>
        db.Labels.AnyAsync(l => l.BoardId == boardId && l.Id != except && l.Name.ToLower() == name.ToLower());
}
