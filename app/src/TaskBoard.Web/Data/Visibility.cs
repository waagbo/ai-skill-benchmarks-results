using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;

namespace TaskBoard.Web.Data;

/// <summary>Membership is part of every query, so other people's boards look like they do not exist.</summary>
internal static class Visibility
{
    public static IQueryable<Board> VisibleTo(this IQueryable<Board> boards, Guid userId) =>
        boards.Where(b => b.DeletedAt == null && b.Members.Any(m => m.UserId == userId));

    public static IQueryable<BoardList> VisibleTo(this IQueryable<BoardList> lists, Guid userId) =>
        lists.Where(l => l.RemovedAt == null && l.Board.DeletedAt == null && l.Board.Members.Any(m => m.UserId == userId));

    /// <summary>Includes archived cards; queries for the board itself leave those out.</summary>
    public static IQueryable<Card> VisibleTo(this IQueryable<Card> cards, Guid userId) =>
        cards.Where(c => c.Board.DeletedAt == null && c.Board.Members.Any(m => m.UserId == userId));

    /// <summary>The user's role on a board, or null if the board does not exist for them.</summary>
    public static Task<BoardRole?> RoleOnAsync(this BoardDbContext db, Guid boardId, Guid userId, CancellationToken ct) =>
        db.BoardMembers
            .Where(m => m.BoardId == boardId && m.UserId == userId && m.Board.DeletedAt == null)
            .Select(m => (BoardRole?)m.Role)
            .SingleOrDefaultAsync(ct);
}
