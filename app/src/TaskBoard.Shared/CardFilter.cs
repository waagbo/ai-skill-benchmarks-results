namespace TaskBoard.Shared;

/// <summary>Which cards to show: those matching the text, if any, and one of the labels, if any.</summary>
public sealed record CardFilter(string Text, IReadOnlyCollection<Guid> LabelIds)
{
    public bool IsActive => !string.IsNullOrWhiteSpace(Text) || LabelIds.Count > 0;

    public bool Matches(CardDto card)
    {
        var text = Text.Trim();
        var textMatches = text.Length == 0
            || card.Title.Contains(text, StringComparison.OrdinalIgnoreCase)
            || card.Description.Contains(text, StringComparison.OrdinalIgnoreCase);

        return textMatches && (LabelIds.Count == 0 || card.LabelIds.Any(LabelIds.Contains));
    }
}
