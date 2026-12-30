using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Rules;
using static TaskBoard.Web.Endpoints.BoardEndpoints;

namespace TaskBoard.Web.Endpoints;

/// <summary>Each board has its own labels, and every member can add and rename them.</summary>
public static class LabelEndpoints
{
    public static void MapLabelEndpoints(this IEndpointRouteBuilder board)
    {
        var labels = board.MapGroup("/labels");

        labels.MapPost("", (Guid boardId, CreateLabelRequest request, ClaimsPrincipal principal, AppDbContext db) =>
            ChangeBoardAsync(db, boardId, principal, async _ =>
            {
                var existing = await db.Labels.Where(l => l.BoardId == boardId).ToListAsync();
                if ((LabelRules.Name(request.Name, existing, renaming: null, out var name) ?? LabelRules.Color(request.Color)) is { } error)
                {
                    return error;
                }

                db.Labels.Add(new Label { BoardId = boardId, Name = name, Color = request.Color });
                return null;
            }));

        labels.MapPut("/{labelId:guid}", (Guid boardId, Guid labelId, RenameLabelRequest request, ClaimsPrincipal principal, AppDbContext db) =>
            ChangeBoardAsync(db, boardId, principal, async _ =>
            {
                var existing = await db.Labels.Where(l => l.BoardId == boardId).ToListAsync();
                var label = existing.Find(l => l.Id == labelId);
                if (label is null)
                {
                    return RuleError.NotFound("That label is not on this board.");
                }

                if (LabelRules.Name(request.Name, existing, labelId, out var name) is { } error)
                {
                    return error;
                }

                label.Name = name;
                return null;
            }));
    }
}
