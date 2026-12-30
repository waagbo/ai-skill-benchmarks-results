using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Features.Cards;

public static class CardLookup
{
    /// <summary>
    /// The card of this board, or null. Archived cards too, also those of removed lists, so that a change to one
    /// can be told apart from a card that does not exist. Does not check who asks: needs the board change lock.
    /// </summary>
    public static Task<Card?> FindCardAsync(
        this AppDbContext db, Guid boardId, Guid cardId, CancellationToken cancel) =>
        db.Lists
            .Where(list => list.BoardId == boardId)
            .SelectMany(list => list.Cards)
            .SingleOrDefaultAsync(card => card.Id == cardId, cancel);
}
