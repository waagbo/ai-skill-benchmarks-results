using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Domain;

namespace TaskBoard.Web.Features.Lists;

internal static class MoveList
{
    public static async Task<Results<NoContent, NotFound, ForbidHttpResult, ValidationProblem>> HandleAsync(
        Guid listId, MoveListRequest request, ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
    {
        var mine = db.Lists.VisibleTo(user.UserId()).Where(l => l.Id == listId);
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

        if (request.Direction is not { } direction || !Enum.IsDefined(direction))
        {
            return Requests.Invalid(nameof(request.Direction), "Move a list left or right.");
        }

        if (!await mine.AnyAsync(ct))
        {
            return TypedResults.NotFound(); // removed, or no longer ours, while we waited
        }

        var lists = await db.Lists.Where(l => l.BoardId == boardId && l.RemovedAt == null).OrderBy(l => l.Position).ToListAsync(ct);
        var order = Ordering.Shift(lists.Select(l => l.Id), listId, direction == ListDirection.Left ? -1 : 1);
        foreach (var list in lists)
        {
            list.Position = order.IndexOf(list.Id);
        }

        await db.SaveChangesAsync(ct);
        await change.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}
