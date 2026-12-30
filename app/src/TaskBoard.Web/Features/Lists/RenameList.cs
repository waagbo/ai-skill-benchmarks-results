using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Domain;

namespace TaskBoard.Web.Features.Lists;

internal static class RenameList
{
    public static async Task<Results<NoContent, NotFound, ForbidHttpResult, ValidationProblem>> HandleAsync(
        Guid listId, ListNameRequest request, ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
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

        if (ListName.Clean(request) is not { } name)
        {
            return ListName.Invalid();
        }

        var list = await mine.SingleOrDefaultAsync(ct);
        if (list is null)
        {
            return TypedResults.NotFound();
        }

        list.Name = name; // for names the last save wins
        await db.SaveChangesAsync(ct);
        await change.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}
