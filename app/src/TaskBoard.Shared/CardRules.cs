using System.Globalization;

namespace TaskBoard.Shared;

public static class CardFilter
{
    /// <summary>
    /// A card is visible when the text is in its title or description, and it has at least one of
    /// the chosen labels. An empty text or an empty choice does not restrict anything.
    /// </summary>
    public static bool Matches(CardDto card, string? text, IReadOnlyCollection<Guid> labelIds)
    {
        var wanted = text?.Trim();
        var textMatches = string.IsNullOrEmpty(wanted)
            || card.Title.Contains(wanted, StringComparison.OrdinalIgnoreCase)
            || card.Description.Contains(wanted, StringComparison.OrdinalIgnoreCase);

        return textMatches && (labelIds.Count == 0 || card.LabelIds.Any(labelIds.Contains));
    }
}

public static class CardPlacement
{
    /// <summary>
    /// Translates a position among the visible cards into "in front of which card", which stays
    /// right when a filter hides some cards of the list.
    /// </summary>
    /// <param name="all">All cards of the target list, in order.</param>
    /// <param name="visible">The cards of the target list that are shown, in order.</param>
    /// <param name="moved">The card being moved. It may or may not be in the target list already.</param>
    /// <param name="newIndex">Where it was dropped among the visible cards.</param>
    /// <returns>The card to insert in front of, or null for the end of the list.</returns>
    public static Guid? BeforeCardId(IReadOnlyList<Guid> all, IReadOnlyList<Guid> visible, Guid moved, int newIndex)
    {
        var shown = visible.Where(id => id != moved).ToList();
        if (newIndex < shown.Count)
        {
            return shown[Math.Max(newIndex, 0)];
        }

        if (shown.Count == 0)
        {
            return null;
        }

        // Dropped after the last visible card: keep it right there, ahead of hidden cards.
        var others = all.Where(id => id != moved).ToList();
        var after = others.IndexOf(shown[^1]) + 1;
        return after < others.Count ? others[after] : null;
    }
}

public static class DueDates
{
    /// <summary>A card is overdue from the day after its due date.</summary>
    public static bool IsOverdue(DateOnly? dueDate, DateOnly today) => dueDate < today;

    /// <summary>"30 Dec", with the year only when the date is far enough away to be ambiguous.</summary>
    public static string Format(DateOnly dueDate, DateOnly today) =>
        dueDate.ToString(
            Math.Abs(dueDate.DayNumber - today.DayNumber) < 180 ? "d MMM" : "d MMM yyyy",
            CultureInfo.InvariantCulture);
}

public static class Initials
{
    /// <summary>"Alice Berg" becomes "AB".</summary>
    public static string Of(string name)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length switch
        {
            0 => "?",
            1 => words[0][..1].ToUpperInvariant(),
            _ => string.Concat(words[0].AsSpan(0, 1), words[^1].AsSpan(0, 1)).ToUpperInvariant(),
        };
    }
}
