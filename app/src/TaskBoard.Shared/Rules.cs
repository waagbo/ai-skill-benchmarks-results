using System.Globalization;

namespace TaskBoard.Shared;

public static class DueDates
{
    public static bool IsOverdue(DateOnly? due, DateOnly today) => due < today;

    public static string Short(DateOnly due) => due.ToString("d MMM", CultureInfo.InvariantCulture);
}

public static class Initials
{
    public static string Of(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var letters = parts.Length switch
        {
            0 => "",
            1 => parts[0][..1],
            _ => parts[0][..1] + parts[^1][..1],
        };
        return letters.ToUpperInvariant();
    }
}

public static class CardFilter
{
    public static bool Matches(CardSummaryDto card, string text, IReadOnlyCollection<Guid> labelIds)
    {
        var wanted = text.Trim();
        var textMatches = wanted.Length == 0
            || card.Title.Contains(wanted, StringComparison.OrdinalIgnoreCase)
            || card.Description.Contains(wanted, StringComparison.OrdinalIgnoreCase);
        return textMatches && (labelIds.Count == 0 || card.LabelIds.Any(labelIds.Contains));
    }
}
