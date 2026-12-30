namespace TaskBoard.Shared;

public enum MoveDirection
{
    Up,
    Down,
    Left,
    Right,
}

/// <summary>All the cards of a list, in order.</summary>
public sealed record CardOrder(Guid ListId, IReadOnlyList<Guid> CardIds);

/// <param name="Index">The place among all cards of the list, not counting the moved card.</param>
public sealed record CardMove(Guid ListId, int Index);

/// <summary>
/// Where a card goes when the person moving it may be seeing only some of the cards. It lands next to the
/// visible card it was dropped on or stepped past; hidden cards keep their order.
/// </summary>
public static class Moves
{
    /// <summary>The move a Shift+arrow asks for, or null if there is nowhere to go that way.</summary>
    public static CardMove? Step(IReadOnlyList<CardOrder> lists, Guid cardId, MoveDirection direction, Func<Guid, bool> isVisible)
    {
        var from = lists.Select((list, index) => (list, index)).First(x => x.list.CardIds.Contains(cardId));
        var others = from.list.CardIds.Where(id => id != cardId).ToList();
        var visible = from.list.CardIds.Where(id => id == cardId || isVisible(id)).ToList();
        var row = visible.IndexOf(cardId);

        switch (direction)
        {
            case MoveDirection.Up:
                return row == 0 ? null : new(from.list.ListId, others.IndexOf(visible[row - 1]));
            case MoveDirection.Down:
                return row == visible.Count - 1 ? null : new(from.list.ListId, others.IndexOf(visible[row + 1]) + 1);
            default:
                var target = from.index + (direction == MoveDirection.Left ? -1 : 1);
                return target < 0 || target >= lists.Count
                    ? null
                    : new(lists[target].ListId, IndexAmong(lists[target].CardIds, isVisible, row));
        }
    }

    /// <summary>
    /// What dropping a card on another card, or on a list itself (<paramref name="targetCardId"/> null),
    /// means; null if it changes nothing or no longer fits the board.
    /// </summary>
    public static CardMove? DropOn(
        IReadOnlyList<CardOrder> lists, Guid cardId, Guid toListId, Guid? targetCardId, Func<Guid, bool> isVisible)
    {
        var to = lists.FirstOrDefault(l => l.ListId == toListId);
        if (to is null || targetCardId == cardId || !lists.Any(l => l.CardIds.Contains(cardId))
            || (targetCardId is { } missing && !to.CardIds.Contains(missing)))
        {
            return null;
        }

        // The dragged card takes the place of the one it is dropped on, as counted while it is still there:
        // after that card when coming from above in the same list, otherwise before it.
        var shown = to.CardIds.Where(id => id == cardId || isVisible(id)).ToList();
        var place = targetCardId is { } target ? shown.IndexOf(target) : shown.Count;
        var others = to.CardIds.Where(id => id != cardId).ToList();
        return new(toListId, IndexAmong(others, isVisible, place));
    }

    /// <summary>
    /// The place among <paramref name="others"/> that shows the card as number <paramref name="visibleIndex"/>
    /// of the visible ones: before the visible card now there, or after the last visible card.
    /// </summary>
    public static int IndexAmong(IReadOnlyList<Guid> others, Func<Guid, bool> isVisible, int visibleIndex)
    {
        var all = others.ToList();
        var visible = all.Where(isVisible).ToList();
        if (visible.Count == 0)
            return all.Count;

        return visibleIndex < visible.Count
            ? all.IndexOf(visible[Math.Max(visibleIndex, 0)])
            : all.IndexOf(visible[^1]) + 1;
    }
}
