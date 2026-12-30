namespace TaskBoard.Rules;

/// <summary>The order of the Cards of a List: by position, the lower the higher up. Positions may have gaps.</summary>
public static class CardOrder
{
    /// <summary>The position for a Card joining the bottom of a List whose Cards have <paramref name="positions"/>.</summary>
    public static int Bottom(IEnumerable<int> positions) =>
        positions.Select(position => position + 1).DefaultIfEmpty(0).Max();

    /// <summary>
    /// The Cards of a List, top to bottom, after <paramref name="card"/>, from this List or another, has landed in
    /// it: just before <paramref name="before"/>, or at the end if that is null. Null if
    /// <paramref name="before"/> is not in the List, and so the move can't be made.
    /// </summary>
    public static IReadOnlyList<T>? Move<T>(IReadOnlyList<T> cards, T card, T? before)
        where T : struct, IEquatable<T>
    {
        if (before is { } same && same.Equals(card))
        {
            return cards.Contains(card) ? cards : null;
        }

        var moved = cards.Where(other => !other.Equals(card)).ToList();
        var at = before is { } next ? moved.IndexOf(next) : moved.Count;
        if (at < 0)
        {
            return null;
        }

        moved.Insert(at, card);
        return moved;
    }

    /// <summary>
    /// Whether that <see cref="Move"/> would leave the List as it is. To be judged on all its Cards: on a filtered
    /// Board a Card can look to be where it was dropped, with hidden Cards still in between.
    /// </summary>
    public static bool IsAlreadyThere<T>(IReadOnlyList<T> cards, T card, T? before)
        where T : struct, IEquatable<T> =>
        Move(cards, card, before)?.SequenceEqual(cards) == true;
}
