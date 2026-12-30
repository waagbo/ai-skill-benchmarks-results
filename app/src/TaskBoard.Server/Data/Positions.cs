namespace TaskBoard.Server.Data;

public static class Positions
{
    /// <summary>
    /// Puts <paramref name="item"/> at <paramref name="index"/> among its siblings and numbers
    /// them all from zero. The item may already be one of the siblings. An index out of range
    /// means the nearest end.
    /// </summary>
    public static void Place<T>(IEnumerable<T> siblings, T item, int index) where T : class, IPositioned
    {
        var ordered = siblings.Where(s => !ReferenceEquals(s, item)).OrderBy(s => s.Position).ToList();
        ordered.Insert(Math.Clamp(index, 0, ordered.Count), item);
        Number(ordered);
    }

    /// <summary>Closes the gaps, keeping the order.</summary>
    public static void Compact<T>(IEnumerable<T> items) where T : IPositioned =>
        Number(items.OrderBy(i => i.Position).ToList());

    private static void Number<T>(List<T> ordered) where T : IPositioned
    {
        for (var i = 0; i < ordered.Count; i++)
        {
            ordered[i].Position = i;
        }
    }
}
