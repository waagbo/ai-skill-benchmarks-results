namespace TaskBoard.Domain;

/// <summary>Where a moved Card lands.</summary>
public static class CardPlacement
{
    /// <summary>
    /// The Cards of the target List, in order, once <paramref name="card"/> is placed before
    /// <paramref name="before"/>, or at the end if that is null. The Card may already be in the List.
    /// Null if <paramref name="before"/> is not in the List.
    /// </summary>
    public static IReadOnlyList<Guid>? Place(IReadOnlyList<Guid> list, Guid card, Guid? before)
    {
        if (before == card)
        {
            return list.Contains(card) ? list : null;
        }

        var placed = list.Where(id => id != card).ToList();
        var index = before is { } next ? placed.IndexOf(next) : placed.Count;
        if (index < 0)
        {
            return null;
        }

        placed.Insert(index, card);
        return placed;
    }
}
