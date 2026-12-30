namespace TaskBoard.Shared;

/// <summary>Which cards the board shows.</summary>
public static class CardFilter
{
    /// <summary>A card needs the text, in its title or description, and one of the labels if any is chosen.</summary>
    public static bool Matches(CardDto card, string? text, IReadOnlyCollection<Guid> labels) =>
        (string.IsNullOrWhiteSpace(text)
            || card.Title.Contains(text, StringComparison.OrdinalIgnoreCase)
            || card.Description.Contains(text, StringComparison.OrdinalIgnoreCase))
        && (labels.Count == 0 || card.LabelIds.Any(labels.Contains));
}
