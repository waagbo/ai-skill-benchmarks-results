using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Api;

internal static class LabelEndpoints
{
    public static void MapLabels(this IEndpointRouteBuilder board)
    {
        var labels = board.MapGroup("/labels");

        labels.MapPost("/", async (Guid boardId, CreateLabelRequest request, AppDbContext db, HttpContext http) =>
        {
            if (!Input.TryClean(request.Name, Limits.LabelName, out var name))
            {
                return Input.Invalid("A label name", Limits.LabelName);
            }

            if (!Enum.IsDefined(request.Color))
            {
                return ApiResults.BadRequest("Unknown label colour.");
            }

            var existing = await db.Labels.Where(l => l.BoardId == boardId).Select(l => l.Name).ToListAsync();
            if (existing.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                return NameTaken(name);
            }

            if (existing.Count >= Limits.LabelsPerBoard)
            {
                return ApiResults.BadRequest($"A board can have at most {Limits.LabelsPerBoard} labels.");
            }

            db.Labels.Add(new Label { BoardId = boardId, Name = name, Color = request.Color });
            await db.SaveChangesAsync();
            return await BoardReader.ReadAsync(db, boardId, http);
        });

        labels.MapPut("/{labelId:guid}", async (
            Guid boardId, Guid labelId, RenameLabelRequest request, AppDbContext db, HttpContext http) =>
        {
            if (!Input.TryClean(request.Name, Limits.LabelName, out var name))
            {
                return Input.Invalid("A label name", Limits.LabelName);
            }

            var all = await db.Labels.Where(l => l.BoardId == boardId).ToListAsync();
            var label = all.SingleOrDefault(l => l.Id == labelId);
            if (label is null)
            {
                return ApiResults.NotFound("The board has no such label.");
            }

            // Names tell labels apart without colour, so they must differ.
            if (all.Any(l => l.Id != labelId && string.Equals(l.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                return NameTaken(name);
            }

            label.Name = name;
            await db.SaveChangesAsync();
            return await BoardReader.ReadAsync(db, boardId, http);
        });
    }

    private static IResult NameTaken(string name) => ApiResults.Conflict($"There is already a label called {name}.");
}
