using TaskBoard.Contracts;

namespace TaskBoard.Client.Services;

/// <summary>Which cards the filter lets through.</summary>
public static class CardFilter
{
    /// <summary>
    /// The text is searched for in the title and the description. With several labels chosen, a card
    /// needs any one of them. Text and labels must both match.
    /// </summary>
    public static bool Matches(CardDto card, string? text, IReadOnlyCollection<Guid> labelIds)
    {
        var wanted = text?.Trim() ?? "";
        return (wanted.Length == 0
                || card.Title.Contains(wanted, StringComparison.CurrentCultureIgnoreCase)
                || card.Description.Contains(wanted, StringComparison.CurrentCultureIgnoreCase))
            && (labelIds.Count == 0 || card.LabelIds.Any(labelIds.Contains));
    }
}
