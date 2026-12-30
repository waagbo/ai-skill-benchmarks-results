using System.Security.Claims;

using Microsoft.EntityFrameworkCore;

using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Boards;

/// <summary>
/// The one way endpoints reach a board and what is on it. Non-members and deleted boards get nothing,
/// which the endpoints answer with 404.
/// </summary>
public sealed class BoardAccess(AppDbContext db, IHttpContextAccessor http)
{
    public Guid UserId => Guid.Parse(http.HttpContext!.User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public IQueryable<Board> Boards
    {
        get
        {
            var userId = UserId;
            return db.Boards.Where(board => board.DeletedAt == null && board.Members.Any(member => member.UserId == userId));
        }
    }

    /// <summary>The board a card is on, archived or not, or null when the user may not see it.</summary>
    public async Task<Guid?> BoardOfCardAsync(Guid cardId, CancellationToken ct) =>
        await db.Cards
            .Where(card => card.Id == cardId && Boards.Any(board => board.Id == card.List.BoardId))
            .Select(card => (Guid?)card.List.BoardId)
            .SingleOrDefaultAsync(ct);

    /// <summary>The board a list is on, removed or not, or null when the user may not see it.</summary>
    public async Task<Guid?> BoardOfListAsync(Guid listId, CancellationToken ct) =>
        await db.Lists
            .Where(list => list.Id == listId && Boards.Any(board => board.Id == list.BoardId))
            .Select(list => (Guid?)list.BoardId)
            .SingleOrDefaultAsync(ct);

    public async Task<BoardRole?> RoleAsync(Guid boardId, CancellationToken ct)
    {
        var userId = UserId;
        return await Boards
            .Where(board => board.Id == boardId)
            .SelectMany(board => board.Members)
            .Where(member => member.UserId == userId)
            .Select(member => (BoardRole?)member.Role)
            .SingleOrDefaultAsync(ct);
    }
}
