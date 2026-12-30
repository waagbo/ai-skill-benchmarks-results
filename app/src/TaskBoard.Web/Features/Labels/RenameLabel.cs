using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Domain;

namespace TaskBoard.Web.Features.Labels;

internal static class RenameLabel
{
    public static async Task<Results<NoContent, NotFound, ForbidHttpResult, ValidationProblem, ProblemHttpResult>> HandleAsync(
        Guid labelId, RenameLabelRequest request, ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
    {
        var boards = db.Boards.VisibleTo(user.UserId());
        var mine = db.Labels.Where(l => l.Id == labelId && boards.Any(b => b.Id == l.BoardId));
        if (await mine.Select(l => (Guid?)l.BoardId).SingleOrDefaultAsync(ct) is not { } boardId)
        {
            return TypedResults.NotFound();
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

        if (TextRules.Required(request.Name, Limits.LabelName) is not { } name
            || TextRules.Required(LabelNames.Normalize(name), Limits.LabelName) is not { } normalized)
        {
            return Requests.Invalid(nameof(request.Name), $"Enter a label name of 1 to {Limits.LabelName} characters.");
        }

        var label = await mine.SingleOrDefaultAsync(ct);
        if (label is null)
        {
            return TypedResults.NotFound();
        }

        if (await db.Labels.AnyAsync(l => l.BoardId == boardId && l.NormalizedName == normalized && l.Id != labelId, ct))
        {
            return Requests.Conflict(LabelNames.Taken);
        }

        (label.Name, label.NormalizedName) = (name, normalized);
        await db.SaveChangesAsync(ct);
        await change.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}
