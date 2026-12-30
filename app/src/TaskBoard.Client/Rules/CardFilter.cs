using TaskBoard.Contracts;

namespace TaskBoard.Client.Rules;

public static class CardFilter
{
    /// <summary>Text and labels must both match; any one of several labels is enough.</summary>
    public static bool Matches(CardDto card, string? text, IReadOnlyCollection<Guid> labelIds)
    {
        var wanted = text?.Trim() ?? "";
        var textMatches = card.Title.Contains(wanted, StringComparison.OrdinalIgnoreCase)
            || card.Description.Contains(wanted, StringComparison.OrdinalIgnoreCase);
        return textMatches && (labelIds.Count == 0 || card.LabelIds.Any(labelIds.Contains));
    }
}
