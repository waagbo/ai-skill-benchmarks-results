using TaskBoard.Contracts;

namespace TaskBoard.Client.Services;

public static class CardFilter
{
    /// <summary>
    /// A card passes when its title or description contains the text, and it has at least one of the
    /// chosen labels. An empty filter lets every card through.
    /// </summary>
    public static bool Matches(CardSummaryDto card, string? text, IReadOnlyCollection<Guid> labelIds)
    {
        var wanted = text?.Trim() ?? "";
        var textMatches = wanted.Length == 0
            || card.Title.Contains(wanted, StringComparison.CurrentCultureIgnoreCase)
            || card.Description.Contains(wanted, StringComparison.CurrentCultureIgnoreCase);
        return textMatches && (labelIds.Count == 0 || card.LabelIds.Any(labelIds.Contains));
    }
}
