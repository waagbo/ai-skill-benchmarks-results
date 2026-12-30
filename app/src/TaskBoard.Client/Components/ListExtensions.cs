namespace TaskBoard.Client.Components;

public static class ListExtensions
{
    /// <summary>
    /// The list with the item in it, at the end if it is new there, or with it left out. The list itself when that is
    /// how it is already.
    /// </summary>
    public static IReadOnlyList<T> With<T>(this IReadOnlyList<T> list, T item, bool on) =>
        list.Contains(item) == on ? list
        : on ? [.. list, item]
        : [.. list.Where(other => !EqualityComparer<T>.Default.Equals(other, item))];
}
