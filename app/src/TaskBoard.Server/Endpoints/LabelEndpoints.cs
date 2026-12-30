using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Endpoints;

public static class LabelEndpoints
{
    public static void MapLabels(this IEndpointRouteBuilder api)
    {
        var labels = api.MapGroup("/boards/{boardId:guid}/labels");

        labels.MapPost("/", (Guid boardId, LabelRequest request, ClaimsPrincipal user, AppDbContext db) =>
            db.ChangeBoardAsync(boardId, user, async _ =>
            {
                var (name, error) = await CheckAsync(db, boardId, null, request);
                if (error is not null)
                {
                    return error;
                }

                var label = new Label { BoardId = boardId, Name = name, Color = request.Color };
                db.Labels.Add(label);
                await db.SaveChangesAsync();
                return Results.Ok(new LabelDto(label.Id, label.Name, label.Color));
            }));

        labels.MapPut("/{labelId:guid}", (Guid boardId, Guid labelId, LabelRequest request, ClaimsPrincipal user, AppDbContext db) =>
            db.ChangeBoardAsync(boardId, user, async _ =>
            {
                var label = await db.Labels.SingleOrDefaultAsync(l => l.Id == labelId && l.BoardId == boardId);
                if (label is null)
                {
                    return Results.NotFound();
                }

                var (name, error) = await CheckAsync(db, boardId, labelId, request);
                if (error is not null)
                {
                    return error;
                }

                label.Name = name;
                label.Color = request.Color;
                return Results.NoContent();
            }));
    }

    /// <summary>Names are unique on a board: the name is what tells two labels of one colour apart.</summary>
    private static async Task<(string Name, IResult? Error)> CheckAsync(AppDbContext db, Guid boardId, Guid? labelId, LabelRequest request)
    {
        if (BoardChange.Name(request.Name, Limits.LabelName) is not { } name)
        {
            return ("", BoardChange.Invalid($"A label needs a name of at most {Limits.LabelName} characters."));
        }

        if (!Enum.IsDefined(request.Color))
        {
            return ("", BoardChange.Invalid("Unknown label colour."));
        }

        var lower = name.ToLower();
        return await db.Labels.AnyAsync(l => l.BoardId == boardId && l.Id != labelId && l.Name.ToLower() == lower)
            ? ("", BoardChange.Invalid($"The board already has a label named {name}."))
            : (name, null);
    }
}
