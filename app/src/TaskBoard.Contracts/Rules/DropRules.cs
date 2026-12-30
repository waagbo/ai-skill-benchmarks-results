namespace TaskBoard.Contracts;

/// <summary>Where a dragged card lands, given the cards shown in the list pointed at, in order.</summary>
public static class DropRules
{
    /// <returns>The card to insert in front of, or null for the end of the list.</returns>
    public static Guid? Before(IReadOnlyList<Guid> shown, Guid dragged, Guid over)
    {
        var from = IndexOf(shown, dragged);
        var to = IndexOf(shown, over);

        // Moving down within a list, the card goes after the one pointed at; otherwise before it.
        if (from >= 0 && from < to)
        {
            return to + 1 < shown.Count ? shown[to + 1] : null;
        }

        return over;
    }

    public static bool IsWhereItIs(IReadOnlyList<Guid> shown, Guid dragged, Guid? before)
    {
        var from = IndexOf(shown, dragged);
        if (from < 0)
        {
            return false;
        }

        Guid? next = from + 1 < shown.Count ? shown[from + 1] : null;
        return before == dragged || before == next;
    }

    private static int IndexOf(IReadOnlyList<Guid> ids, Guid id)
    {
        for (var i = 0; i < ids.Count; i++)
        {
            if (ids[i] == id)
            {
                return i;
            }
        }

        return -1;
    }
}
