namespace TaskBoard.Web.Domain;

public static class Ordering
{
    /// <summary>The order after putting <paramref name="moved"/> before another card, or else at the end.</summary>
    public static List<Guid> Place(IEnumerable<Guid> current, Guid moved, Guid? before)
    {
        var order = current.Where(id => id != moved).ToList();
        var index = before is { } id ? order.IndexOf(id) : -1;
        order.Insert(index < 0 ? order.Count : index, moved);
        return order;
    }

    /// <summary>The order after swapping an item with its neighbour; unchanged at either end.</summary>
    public static List<Guid> Shift(IEnumerable<Guid> current, Guid moved, int offset)
    {
        var order = current.ToList();
        var from = order.IndexOf(moved);
        var to = from + offset;
        if (from >= 0 && to >= 0 && to < order.Count)
        {
            (order[from], order[to]) = (order[to], order[from]);
        }

        return order;
    }
}
