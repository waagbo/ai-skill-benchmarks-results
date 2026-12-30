namespace TaskBoard.Shared;

/// <summary>Order of cards in a list. A place is named by the card that follows it, so hidden cards do not shift it.</summary>
public static class CardOrder
{
    public static List<Guid> Insert(IEnumerable<Guid> cards, Guid card, Guid? before)
    {
        var order = cards.Where(id => id != card).ToList();
        var index = before is { } anchor ? order.IndexOf(anchor) : -1;
        order.Insert(index < 0 ? order.Count : index, card);
        return order;
    }

    /// <summary>The card that follows when <paramref name="card"/> is dropped at an index among the cards shown.</summary>
    public static Guid? AnchorAt(IEnumerable<Guid> shown, Guid card, int index)
    {
        var others = shown.Where(id => id != card).ToList();
        return index >= 0 && index < others.Count ? others[index] : null;
    }

    /// <summary>The anchor when <paramref name="card"/> is dropped on <paramref name="target"/>, or on the list's end.</summary>
    public static Guid? AnchorForDrop(IReadOnlyList<Guid> shown, Guid card, Guid? target)
    {
        var order = shown.ToList();
        var from = order.IndexOf(card);
        var to = target is { } id ? order.IndexOf(id) : -1;
        if (to < 0)
        {
            return null;
        }

        // Moving down within the list, the card takes the target's place, which is after it.
        return from >= 0 && from < to ? order.ElementAtOrDefault(to + 1) is var next && next != Guid.Empty ? next : null : order[to];
    }

    /// <summary>The anchor that moves a card one place up (-1) or down (1), if it can go that way.</summary>
    public static bool TryStep(IReadOnlyList<Guid> shown, Guid card, int step, out Guid? before)
    {
        var order = shown.ToList();
        var from = order.IndexOf(card);
        var to = from + step;
        before = null;
        if (from < 0 || to < 0 || to >= order.Count)
        {
            return false;
        }

        before = AnchorAt(order, card, to);
        return true;
    }

    public static BoardDto Move(BoardDto board, Guid cardId, Guid targetListId, Guid? before)
    {
        var card = board.Lists.SelectMany(list => list.Cards).FirstOrDefault(c => c.Id == cardId);
        if (card is null || board.Lists.All(list => list.Id != targetListId))
        {
            return board;
        }

        var lists = board.Lists.Select(list =>
        {
            var cards = list.Cards.Where(c => c.Id != cardId).ToList();
            if (list.Id == targetListId)
            {
                var index = cards.FindIndex(c => c.Id == before);
                cards.Insert(index < 0 ? cards.Count : index, card with { ListId = targetListId });
            }

            return list with { Cards = cards };
        });
        return board with { Lists = lists.ToList() };
    }
}

public sealed record MoveCardRequest(Guid ExpectedListId, Guid TargetListId, Guid? BeforeCardId);
