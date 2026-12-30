namespace TaskBoard.Rules;

public static class CardPlacement
{
    /// <summary>
    /// The cards of a list, from top to bottom, once <paramref name="card"/> has been moved into it or within it.
    /// It lands just before <paramref name="before"/>, or at the end if that is null or not in the list. The other
    /// cards keep their order, so a move made while a filter hides some of them leaves those where they were.
    /// </summary>
    public static T[] Place<T>(IReadOnlyList<T> list, T card, T? before)
        where T : class
    {
        if (card.Equals(before) && list.Contains(card))
        {
            return [.. list];
        }

        var others = list.Where(other => !other.Equals(card)).ToList();
        var index = before is null ? -1 : others.IndexOf(before);
        others.Insert(index < 0 ? others.Count : index, card);
        return [.. others];
    }
}
