using TaskBoard.Shared;

namespace TaskBoard.Client.Services;

/// <summary>The rules of what the board shows, apart from how it looks.</summary>
public static class BoardView
{
    /// <summary>A card shows when its title or description holds the text, and it has one of the labels.</summary>
    public static bool Matches(CardDto card, string? text, IReadOnlySet<Guid> labelIds)
    {
        var search = text?.Trim() ?? "";
        return (search.Length == 0
                || card.Title.Contains(search, StringComparison.OrdinalIgnoreCase)
                || card.Description.Contains(search, StringComparison.OrdinalIgnoreCase))
            && (labelIds.Count == 0 || card.LabelIds.Any(labelIds.Contains));
    }

    /// <summary>
    /// Turns a place among the visible cards into the card to go before, which the server
    /// understands also when a filter hides some cards. Null means the end of the list.
    /// </summary>
    /// <param name="index">The place among the visible cards, not counting the moved card.</param>
    public static Guid? CardToGoBefore(
        IReadOnlyList<CardDto> all, IReadOnlyList<CardDto> visible, Guid movedCardId, int index)
    {
        var others = visible.Where(c => c.Id != movedCardId).ToList();
        if (index < others.Count)
        {
            return others[Math.Max(index, 0)].Id;
        }

        if (others.Count == 0)
        {
            return null;
        }

        // Right after the last visible card, so before the hidden cards that follow it.
        var rest = all.Where(c => c.Id != movedCardId).ToList();
        var after = rest.FindIndex(c => c.Id == others[^1].Id) + 1;
        return after < rest.Count ? rest[after].Id : null;
    }

    public static bool IsOverdue(DateOnly? due, DateOnly today) => due < today;

    public static string ShortDate(DateOnly date) =>
        date.ToString("d MMM", System.Globalization.CultureInfo.InvariantCulture);
}
