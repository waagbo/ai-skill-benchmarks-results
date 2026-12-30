namespace TaskBoard.Shared;

public static class Rules
{
    public static bool IsOverdue(DateOnly? due, DateOnly today) => due < today;

    public static bool Matches(CardDto card, string text, IReadOnlyCollection<Guid> labelIds)
    {
        var search = text.Trim();
        var textMatches = search.Length == 0
            || card.Title.Contains(search, StringComparison.OrdinalIgnoreCase)
            || card.Description.Contains(search, StringComparison.OrdinalIgnoreCase);
        return textMatches && (labelIds.Count == 0 || card.LabelIds.Any(labelIds.Contains));
    }

    public static string Initials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => "?",
            1 => char.ToUpperInvariant(parts[0][0]).ToString(),
            _ => $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[^1][0])}",
        };
    }
}
