using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features;

/// <summary>Positions are 0, 1, 2 … within a board's lists and within a list's cards.</summary>
public static class Ordering
{
    public static void Shift<T>(List<T> ordered, T item, int offset)
        where T : class, IPositioned
    {
        var target = Math.Clamp(ordered.IndexOf(item) + Math.Sign(offset), 0, ordered.Count - 1);
        ordered.Remove(item);
        ordered.Insert(target, item);
        Renumber(ordered);
    }

    /// <summary>Puts the item before <paramref name="before"/>, or last when that is null.</summary>
    public static void Place<T>(List<T> ordered, T item, T? before)
        where T : class, IPositioned
    {
        if (item != before)
        {
            ordered.Remove(item);
            ordered.Insert(before is null ? ordered.Count : ordered.IndexOf(before), item);
        }

        Renumber(ordered);
    }

    public static void Renumber<T>(IReadOnlyList<T> ordered)
        where T : class, IPositioned
    {
        for (var i = 0; i < ordered.Count; i++)
        {
            ordered[i].Position = i;
        }
    }
}
