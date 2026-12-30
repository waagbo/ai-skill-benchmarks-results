using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Api;

public static class LabelEndpoints
{
    public static void MapLabelEndpoints(this RouteGroupBuilder board)
    {
        board.MapPost("/labels", async (Guid boardId, CreateLabelRequest request, AppDbContext db,
            CancellationToken cancellation) =>
        {
            if (!Problems.TryText(request.Name, Limits.LabelName, out var name))
            {
                return Problems.Invalid($"A label needs a name of at most {Limits.LabelName} characters.");
            }

            if (!Enum.IsDefined(request.Color))
            {
                return Problems.Invalid("Pick one of the label colours.");
            }

            // Two labels with one name could only be told apart by colour.
            if (await db.Labels.AnyAsync(l => l.BoardId == boardId && l.Name.ToLower() == name.ToLower(), cancellation))
            {
                return Problems.Conflict("The board already has a label with that name.");
            }

            var label = new Label { BoardId = boardId, Name = name, Color = request.Color };
            db.Labels.Add(label);
            await db.SaveChangesAsync(cancellation);
            return Results.Ok(new LabelDto(label.Id, label.Name, label.Color));
        });
    }
}
