namespace TaskBoard.Contracts;

/// <summary>Reordering rules shared by the server, which stores the order, and the client, which shows it at once.</summary>
public static class Ordering
{
    /// <summary>Moves <paramref name="item"/> before <paramref name="before"/>, or to the end.</summary>
    public static void PlaceBefore<T>(List<T> items, T item, T? before) where T : class
    {
        items.Remove(item);
        var index = before is null ? -1 : items.IndexOf(before);
        items.Insert(index < 0 ? items.Count : index, item);
    }

    /// <summary>Moves <paramref name="item"/> to <paramref name="index"/>, limited to the ends of the list.</summary>
    public static void PlaceAt<T>(List<T> items, T item, int index)
    {
        items.Remove(item);
        items.Insert(Math.Clamp(index, 0, items.Count), item);
    }
}
