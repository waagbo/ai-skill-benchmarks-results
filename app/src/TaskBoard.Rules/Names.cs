namespace TaskBoard.Rules;

/// <summary>
/// Whether a name is valid: of a Board, List, Card or Label, or the text of a Checklist item.
/// A name is stored trimmed, so surrounding spaces don't count.
/// </summary>
public static class Names
{
    public const int MaxLength = 200;

    /// <summary>
    /// What is wrong with the name, in words for the User, or null if nothing is.
    /// <paramref name="noun"/> is what the User knows it as: a Card's is its "title".
    /// </summary>
    public static string? Problem(string? name, string noun = "name")
    {
        var trimmed = name?.Trim() ?? "";
        if (trimmed.Length == 0)
        {
            return $"Enter a {noun}.";
        }

        if (trimmed.Length > MaxLength)
        {
            return $"A {noun} can be at most {MaxLength} characters.";
        }

        // The database can't store a null character. Everything else is kept, such as a pasted tab.
        return trimmed.Contains('\0') ? $"A {noun} can't contain the null character." : null;
    }

    /// <summary>
    /// Whether the name is one of <paramref name="used"/>, ignoring case, where names must be unique:
    /// Lists and Labels of one Board. <paramref name="used"/> holds names as they are stored.
    /// </summary>
    public static bool IsTaken(string name, IEnumerable<string> used) =>
        used.Contains(name.Trim(), StringComparer.OrdinalIgnoreCase);
}
