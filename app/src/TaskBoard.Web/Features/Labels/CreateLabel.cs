using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Domain;

namespace TaskBoard.Web.Features.Labels;

internal static class CreateLabel
{
    public static async Task<Results<NoContent, NotFound, ForbidHttpResult, ValidationProblem, ProblemHttpResult>> HandleAsync(
        Guid boardId, CreateLabelRequest request, ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
    {
        if (await db.RoleOnAsync(boardId, user.UserId(), ct) is null)
        {
            return TypedResults.NotFound(); // outsiders never take the lock
        }

        await using var change = await db.LockBoardAsync(boardId, ct);
        if (await db.RoleOnAsync(boardId, user.UserId(), ct) is not { } role)
        {
            return TypedResults.NotFound();
        }

        if (!BoardPermissions.CanEdit(role))
        {
            return TypedResults.Forbid();
        }

        if (TextRules.Required(request.Name, Limits.LabelName) is not { } name || !Enum.IsDefined(request.Color)
            || TextRules.Required(LabelNames.Normalize(name), Limits.LabelName) is not { } normalized)
        {
            return Requests.Invalid(nameof(request.Name), $"Enter a label name of 1 to {Limits.LabelName} characters and choose a colour.");
        }

        if (await db.Labels.AnyAsync(l => l.BoardId == boardId && l.NormalizedName == normalized, ct))
        {
            return Requests.Conflict(LabelNames.Taken);
        }

        db.Labels.Add(new Label { BoardId = boardId, Name = name, NormalizedName = normalized, Color = request.Color });
        await db.SaveChangesAsync(ct);
        await change.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}
