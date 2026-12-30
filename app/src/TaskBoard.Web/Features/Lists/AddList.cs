using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Domain;

namespace TaskBoard.Web.Features.Lists;

internal static class AddList
{
    public static async Task<Results<NoContent, NotFound, ForbidHttpResult, ValidationProblem>> HandleAsync(
        Guid boardId, ListNameRequest request, ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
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

        if (ListName.Clean(request) is not { } name)
        {
            return ListName.Invalid();
        }

        var last = await db.Lists.Where(l => l.BoardId == boardId && l.RemovedAt == null).MaxAsync(l => (int?)l.Position, ct);
        db.Lists.Add(new BoardList { BoardId = boardId, Name = name, Position = (last ?? -1) + 1 });
        await db.SaveChangesAsync(ct);
        await change.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}
