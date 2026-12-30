using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Boards;

/// <summary>The one definition of who may see a board. Every board endpoint goes through it.</summary>
internal static class BoardAccess
{
    public static Guid GetUserId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static IQueryable<Board> VisibleTo(this IQueryable<Board> boards, Guid userId) =>
        boards.Where(b => b.DeletedAt == null && b.Members.Any(m => m.UserId == userId));

    /// <summary>The board's owner, or null if the board does not exist for <paramref name="userId"/>.</summary>
    public static Task<Guid?> OwnerOfAsync(this BoardDbContext db, Guid boardId, Guid userId, CancellationToken ct) =>
        db.Boards.VisibleTo(userId).Where(b => b.Id == boardId).Select(b => (Guid?)b.OwnerId).SingleOrDefaultAsync(ct);

    public static Task<bool> IsMemberAsync(this BoardDbContext db, Guid boardId, Guid userId, CancellationToken ct) =>
        db.Boards.VisibleTo(userId).AnyAsync(b => b.Id == boardId, ct);
}
