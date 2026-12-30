using TaskBoard.Shared.Contracts;

namespace TaskBoard.Shared;

public static class CardRules
{
    public static bool Matches(CardDto card, string? text, Guid? labelId)
    {
        var textMatches = string.IsNullOrWhiteSpace(text)
            || card.Title.Contains(text.Trim(), StringComparison.OrdinalIgnoreCase)
            || card.Description.Contains(text.Trim(), StringComparison.OrdinalIgnoreCase);

        var labelMatches = !labelId.HasValue || card.Labels.Any(label => label.Id == labelId.Value);
        return textMatches && labelMatches;
    }

    public static bool IsOverdue(CardDto card, DateOnly today) =>
        card.DueDate.HasValue && card.DueDate.Value < today;

    public static (int Done, int Total) ChecklistProgress(CardDto card) =>
        (card.Checklist.Count(item => item.IsDone), card.Checklist.Count);

    public static string FormatDueDate(DateOnly dueDate, DateOnly today)
    {
        if (dueDate == today)
        {
            return "Today";
        }

        return dueDate.ToString("dd MMM");
    }
}
