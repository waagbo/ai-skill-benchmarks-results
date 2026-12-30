namespace TaskBoard.Shared;

public static class Limits
{
    public const int Name = 100;
    public const int LabelName = 30;
    public const int Title = 200;
    public const int Description = 5000;
    public const int ChecklistItem = 200;
    public const int ChecklistItems = 100;
}

public static class Rules
{
    public static bool IsOverdue(DateOnly? due, DateOnly today) => due < today;

    public static (int Done, int Total) Progress(IReadOnlyCollection<ChecklistItemDto> items) =>
        (items.Count(i => i.Done), items.Count);

    /// <summary>Text AND labels must match. Several selected labels mean any of them.</summary>
    public static bool Matches(CardDto card, string? text, IReadOnlyCollection<Guid> labelIds)
    {
        var needle = text?.Trim() ?? "";
        var textMatches = needle.Length == 0
            || card.Title.Contains(needle, StringComparison.OrdinalIgnoreCase)
            || card.Description.Contains(needle, StringComparison.OrdinalIgnoreCase);
        return textMatches && (labelIds.Count == 0 || card.LabelIds.Any(labelIds.Contains));
    }

    public static string Initials(string name)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) return "?";
        var initials = words.Length == 1 ? $"{words[0][0]}" : $"{words[0][0]}{words[^1][0]}";
        return initials.ToUpperInvariant();
    }

    /// <summary>Returns the message to show, or null when the text is acceptable. Surrounding spaces do not count.</summary>
    public static string? CheckText(string? value, string what, int max, bool required = true)
    {
        var text = value?.Trim() ?? "";
        if (required && text.Length == 0) return $"{what} is required.";
        return text.Length > max ? $"{what} can be at most {max} characters." : null;
    }

    /// <summary>The new order after putting <paramref name="moving"/> before <paramref name="before"/>, or last.</summary>
    public static List<T> Place<T>(IEnumerable<T> items, T moving, T? before) where T : struct
    {
        var order = items.ToList();
        if (before is { } same && same.Equals(moving)) return order;
        order.Remove(moving);
        var at = before is { } b ? order.IndexOf(b) : -1;
        order.Insert(at < 0 ? order.Count : at, moving);
        return order;
    }

    /// <summary>
    /// The card that a card dropped on <paramref name="target"/> goes before, or null for the end of the list.
    /// </summary>
    public static Guid? DropBefore(IReadOnlyList<Guid> list, Guid dragged, Guid target)
    {
        var order = list.ToList();
        var from = order.IndexOf(dragged);
        var to = order.IndexOf(target);
        if (from < 0 || from > to) return target;
        return to + 1 < order.Count ? order[to + 1] : null;
    }
}
