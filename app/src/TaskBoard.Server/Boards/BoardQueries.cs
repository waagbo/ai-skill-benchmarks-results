using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Server.Boards;

/// <summary>Which lists and cards are on a board, and their order. Only <see cref="EverOn"/> gives what was removed.</summary>
public static class BoardQueries
{
    /// <summary>The user's memberships. A deleted board is nobody's any more.</summary>
    public static IQueryable<BoardMember> MembershipsOf(this AppDbContext db, Guid userId) =>
        db.BoardMembers.Where(m => m.UserId == userId && m.Board.ArchivedAt == null);

    public static IQueryable<BoardList> ListsOn(this AppDbContext db, Guid boardId) =>
        db.Lists.Where(l => l.BoardId == boardId && l.ArchivedAt == null);

    public static IQueryable<Card> CardsIn(this AppDbContext db, Guid listId) =>
        db.CardsNotRemoved().Where(c => c.ListId == listId);

    public static IQueryable<Card> CardsOn(this AppDbContext db, Guid boardId)
    {
        var lists = db.ListsOn(boardId);
        return db.CardsNotRemoved().Where(c => lists.Any(l => l.Id == c.ListId));
    }

    /// <summary>Every card that is or was on the board, the removed ones too: for a change to one card.</summary>
    public static IQueryable<Card> EverOn(this AppDbContext db, Guid boardId) =>
        db.Cards.Where(c => db.Lists.Any(l => l.Id == c.ListId && l.BoardId == boardId));

    /// <summary>A card's checklist and what it names, as <see cref="Card.Content"/> reads them.</summary>
    public static IQueryable<Card> WithParts(this IQueryable<Card> cards) => cards
        .Include(c => c.Labels)
        .Include(c => c.Checklist.Where(i => i.ArchivedAt == null))
        .Include(c => c.Assignees)
        .AsSplitQuery();

    /// <summary>The members of a board, in the order they show in: the Owner first, then by name.</summary>
    public static IOrderedQueryable<BoardMember> MembersOn(this AppDbContext db, Guid boardId) =>
        db.BoardMembers
            .Where(m => m.BoardId == boardId)
            .OrderByDescending(m => m.Role == BoardRole.Owner).ThenBy(m => m.User.DisplayName).ThenBy(m => m.UserId);

    public static IOrderedQueryable<T> InOrder<T>(this IQueryable<T> rows)
        where T : class, IPositioned =>
        rows.OrderBy(row => row.Position).ThenBy(row => row.Id);

    private static IQueryable<Card> CardsNotRemoved(this AppDbContext db) => db.Cards.Where(c => c.ArchivedAt == null);
}
