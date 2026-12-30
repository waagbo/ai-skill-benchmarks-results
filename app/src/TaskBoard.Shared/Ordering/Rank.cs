namespace TaskBoard.Shared.Ordering;

/// <summary>
/// The position of a List on its Board or of a Card in its List: a string, ordered ordinally
/// (collation "C" in the database). There is always another one between two, so moving one item
/// changes only that item.
/// </summary>
public static class Rank
{
    private const string Digits = "0123456789abcdefghijklmnopqrstuvwxyz";

    /// <param name="before">The rank of the item in front, or null at the start.</param>
    /// <param name="after">The rank of the item behind, or null at the end.</param>
    public static string Between(string? before, string? after)
    {
        if (before is not null && after is not null && string.CompareOrdinal(before, after) >= 0)
            throw new ArgumentException($"'{before}' is not before '{after}'.");

        // Adding at an end is the common case, so it takes a single step to keep ranks short.
        if (after is null && before is not null)
            return Above(before);
        if (before is null && after is not null)
            return Below(after);
        return Middle(before ?? "", after);
    }

    private static string Above(string rank)
    {
        var i = 0;
        while (i < rank.Length && rank[i] == Digits[^1])
            i++;
        return i == rank.Length
            ? rank + Digits[1]
            : rank[..i] + Digits[Digits.IndexOf(rank[i]) + 1];
    }

    // No rank ends in the lowest digit, so that there is always room below it.
    private static string Below(string rank)
    {
        var i = 0;
        while (rank[i] == Digits[0])
            i++;
        var digit = Digits.IndexOf(rank[i]);
        return digit > 1
            ? rank[..i] + Digits[digit - 1]
            : rank[..i] + Digits[0] + Digits[^1];
    }

    private static string Middle(string low, string? high)
    {
        if (high is not null)
        {
            var same = 0;
            while (same < high.Length && (same < low.Length ? low[same] : Digits[0]) == high[same])
                same++;
            if (same > 0)
                return high[..same] + Middle(low.Length > same ? low[same..] : "", high[same..]);
        }

        var from = low.Length > 0 ? Digits.IndexOf(low[0]) : 0;
        var to = high is not null ? Digits.IndexOf(high[0]) : Digits.Length;
        if (to - from > 1)
            return Digits[(from + to) / 2].ToString();
        if (high is { Length: > 1 })
            return high[..1];
        return Digits[from] + Middle(low.Length > 0 ? low[1..] : "", null);
    }
}
