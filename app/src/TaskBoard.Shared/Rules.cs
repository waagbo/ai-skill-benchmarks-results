using System.Globalization;

namespace TaskBoard.Shared;

public static class DueDates
{
    /// <summary>Overdue from the day after the due date. <paramref name="today"/> is the viewer's date.</summary>
    public static bool IsOverdue(DateOnly due, DateOnly today) => today > due;

    /// <summary>"30 Dec", with the year when it is not the current one.</summary>
    public static string Format(DateOnly date, DateOnly today) =>
        date.ToString(date.Year == today.Year ? "d MMM" : "d MMM yyyy", CultureInfo.InvariantCulture);
}

public static class People
{
    /// <summary>The first letter of the first and of the last name.</summary>
    public static string Initials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
        {
            return "?";
        }

        // A whole text element, so that a letter made of two code units is not cut in half.
        static string First(string part) => StringInfo.GetNextTextElement(part).ToUpperInvariant();
        return parts.Length == 1 ? First(parts[0]) : First(parts[0]) + First(parts[^1]);
    }
}

public static class CardFilter
{
    public static bool Matches(CardDto card, string text, IReadOnlyCollection<Guid> labels)
    {
        var wanted = text.Trim();
        return (wanted.Length == 0
                || card.Title.Contains(wanted, StringComparison.OrdinalIgnoreCase)
                || card.Description.Contains(wanted, StringComparison.OrdinalIgnoreCase))
            && (labels.Count == 0 || card.LabelIds.Any(labels.Contains));
    }
}

/// <summary>A drag that changes something: the card goes above <paramref name="Before"/>, or to the bottom.</summary>
public record CardMove(Guid? Before);

public static class Drop
{
    /// <summary>
    /// Where a dragged card lands in a list. <paramref name="cards"/> are all cards of that list, from top to bottom,
    /// and <paramref name="target"/> is the card it was dropped on, or null. Null is returned when nothing changes.
    /// </summary>
    public static CardMove? Plan(IReadOnlyList<Guid> cards, Guid dragged, Guid? target, bool filtered)
    {
        var order = cards.ToList();
        var from = order.IndexOf(dragged);
        if (target == dragged)
        {
            return null;
        }

        var to = target is { } card ? order.IndexOf(card) : -1;
        order.Remove(dragged);
        // Unfiltered, a card dragged down takes the place of the card it is dropped on. Otherwise it goes above that card.
        var index = to < 0 ? order.Count : !filtered && from >= 0 && from < to ? order.IndexOf(target!.Value) + 1 : order.IndexOf(target!.Value);
        Guid? before = index < order.Count ? order[index] : null;
        order.Insert(index, dragged);
        return order.SequenceEqual(cards) ? null : new CardMove(before);
    }
}
