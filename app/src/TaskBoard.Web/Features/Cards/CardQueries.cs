using Microsoft.EntityFrameworkCore;
using TaskBoard.Rules;

namespace TaskBoard.Web.Features.Cards;

public static class CardQueries
{
    /// <summary>A Board's Cards, those of one List top to bottom. Archived cards are not among them.</summary>
    public static IQueryable<Card> OfBoard(this IQueryable<Card> cards, Guid boardId) =>
        cards.AllOfBoard(boardId).Where(card => !card.IsArchived)
            .OrderBy(card => card.Position).ThenBy(card => card.Id);

    /// <summary>
    /// Every Card of a Board, Archived cards too: for a change that must not miss one, such as unassigning a
    /// removed Member.
    /// </summary>
    public static IQueryable<Card> AllOfBoard(this IQueryable<Card> cards, Guid boardId) =>
        cards.Where(card => card.List.BoardId == boardId);

    /// <summary>The position for a Card joining the bottom of a List. Call under the Board lock.</summary>
    public static async Task<int> BottomOfListAsync(
        this IQueryable<Card> cards, Guid listId, CancellationToken cancellationToken) =>
        CardOrder.Bottom(await cards.Where(card => card.ListId == listId).Select(card => card.Position)
            .ToListAsync(cancellationToken));
}
