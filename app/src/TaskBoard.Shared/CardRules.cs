using System.Globalization;

namespace TaskBoard.Shared;

public static class CardRules
{
    /// <summary>A card matches when its title or description holds the text and it has any of the chosen labels.</summary>
    public static bool Matches(CardDto card, string? text, IReadOnlyCollection<Guid> labelIds)
    {
        var needle = text?.Trim();
        var textMatches = string.IsNullOrEmpty(needle)
            || card.Title.Contains(needle, StringComparison.OrdinalIgnoreCase)
            || card.Description.Contains(needle, StringComparison.OrdinalIgnoreCase);

        return textMatches && (labelIds.Count == 0 || card.LabelIds.Any(labelIds.Contains));
    }

    /// <summary>A card due today is not overdue yet.</summary>
    public static bool IsOverdue(DateOnly? dueDate, DateOnly today) => dueDate < today;

    /// <summary>"30 Dec", with the year only when the date is more than half a year away.</summary>
    public static string FormatDueDate(DateOnly dueDate, DateOnly today)
    {
        var format = Math.Abs(dueDate.DayNumber - today.DayNumber) > 182 ? "d MMM yyyy" : "d MMM";
        return dueDate.ToString(format, CultureInfo.InvariantCulture);
    }
}
