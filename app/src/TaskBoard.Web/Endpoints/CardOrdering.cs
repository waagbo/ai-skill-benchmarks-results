using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Endpoints;

/// <summary>Keeps the card positions of a list numbered 0, 1, 2. Call these while holding the board lock.</summary>
public static class CardOrdering
{
    public static async Task PlaceAsync(
        AppDbContext db, Card card, Guid listId, Guid? beforeCardId, CancellationToken ct)
    {
        var sourceListId = card.ListId;
        if (sourceListId == listId && beforeCardId == card.Id)
        {
            return;
        }

        var target = await OthersAsync(db, listId, card.Id, ct);

        // A card to insert before that has meanwhile moved or gone puts this card at the end.
        var index = target.FindIndex(c => c.Id == beforeCardId);
        target.Insert(index < 0 ? target.Count : index, card);
        card.ListId = listId;
        Renumber(target);

        if (sourceListId != listId)
        {
            Renumber(await OthersAsync(db, sourceListId, card.Id, ct));
        }
    }

    public static async Task CloseGapAsync(AppDbContext db, Card removed, CancellationToken ct) =>
        Renumber(await OthersAsync(db, removed.ListId, removed.Id, ct));

    private static Task<List<Card>> OthersAsync(AppDbContext db, Guid listId, Guid exceptCardId, CancellationToken ct) =>
        db.Cards.Where(c => c.ListId == listId && c.Id != exceptCardId).OrderBy(c => c.Position).ToListAsync(ct);

    private static void Renumber(List<Card> cards)
    {
        for (var i = 0; i < cards.Count; i++)
        {
            cards[i].Position = i;
        }
    }
}
