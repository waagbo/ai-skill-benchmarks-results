namespace TaskBoard.Shared;

public static class CardFilter
{
    public static bool Matches(
        string title,
        string description,
        IReadOnlyCollection<Guid> cardLabels,
        string? text,
        IReadOnlyCollection<Guid> selectedLabels)
    {
        var search = text?.Trim() ?? "";
        var textMatches = search.Length == 0
            || title.Contains(search, StringComparison.OrdinalIgnoreCase)
            || description.Contains(search, StringComparison.OrdinalIgnoreCase);

        return textMatches && (selectedLabels.Count == 0 || cardLabels.Any(selectedLabels.Contains));
    }
}
