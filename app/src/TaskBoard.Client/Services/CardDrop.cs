using TaskBoard.Contracts;

namespace TaskBoard.Client.Services;

/// <summary>Something that can be dragged or dropped on: a card, or a list when <see cref="CardId"/> is null.</summary>
public record DragItem(Guid ListId, Guid? CardId);

public static class CardDrop
{
    /// <summary>
    /// Where a dropped card goes in <paramref name="cards"/>, the list it was dropped in: before the card
    /// returned, or at the end when that is null. Dropped on a card, it takes that card's place.
    /// </summary>
    public static Guid? Before(IReadOnlyList<CardSummaryDto> cards, Guid dragged, Guid? droppedOn)
    {
        var from = IndexOf(cards, dragged);
        var to = droppedOn is { } id ? IndexOf(cards, id) : -1;
        if (to < 0)
        {
            return null;
        }

        // Moving down within a list, "its place" is after the card: the cards in between move up.
        var movingDown = from >= 0 && from < to;
        return !movingDown ? droppedOn : to + 1 < cards.Count ? cards[to + 1].Id : null;
    }

    private static int IndexOf(IReadOnlyList<CardSummaryDto> cards, Guid id)
    {
        for (var i = 0; i < cards.Count; i++)
        {
            if (cards[i].Id == id)
            {
                return i;
            }
        }

        return -1;
    }
}
