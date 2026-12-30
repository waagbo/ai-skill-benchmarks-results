using TaskBoard.Web.Data;

namespace TaskBoard.Web.Rules;

/// <summary>The order of lists on a board and of cards in a list.</summary>
public static class Ordering
{
    /// <summary>The position that comes after all the given ones.</summary>
    public static int After(IEnumerable<int> positions) => positions.DefaultIfEmpty(-1).Max() + 1;

    /// <summary>Puts a card into a list in front of another card, or at the end.</summary>
    /// <param name="others">The other cards on the board in the target list, in order.</param>
    public static void PlaceCard(Card card, IReadOnlyList<Card> others, Guid listId, Guid? beforeCardId)
    {
        if (beforeCardId == card.Id)
        {
            return;
        }

        var cards = others.Where(c => c.Id != card.Id).ToList();

        // If the card it was dropped in front of has gone in the meantime, it goes to the end.
        var index = cards.FindIndex(c => c.Id == beforeCardId);
        cards.Insert(index < 0 ? cards.Count : index, card);

        card.ListId = listId;
        card.MoveCount++;
        for (var i = 0; i < cards.Count; i++)
        {
            cards[i].Position = i;
        }
    }

    /// <summary>Moves a list to an index among the lists of its board.</summary>
    /// <param name="lists">All lists of the board, in order.</param>
    public static void MoveList(IReadOnlyList<BoardList> lists, BoardList list, int index)
    {
        var order = lists.Where(l => l != list).ToList();
        order.Insert(Math.Clamp(index, 0, order.Count), list);
        for (var i = 0; i < order.Count; i++)
        {
            order[i].Position = i;
        }
    }
}
