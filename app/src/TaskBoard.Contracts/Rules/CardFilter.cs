namespace TaskBoard.Contracts;

public static class CardFilter
{
    /// <summary>Whether a card that has only this title, as a new one does, is filtered out.</summary>
    public static bool HidesNewCard(string title, string? text, IReadOnlyCollection<Guid> labelIds) =>
        labelIds.Count > 0 || !title.Contains(text?.Trim() ?? "", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The text must be in the title or description, and the card must have one of the selected
    /// labels. Either condition is met when it is left empty.
    /// </summary>
    public static bool Matches(CardDto card, string? text, IReadOnlyCollection<Guid> labelIds)
    {
        var wanted = text?.Trim() ?? "";
        var textMatches = card.Title.Contains(wanted, StringComparison.OrdinalIgnoreCase)
            || card.Description.Contains(wanted, StringComparison.OrdinalIgnoreCase);

        return textMatches && (labelIds.Count == 0 || card.LabelIds.Any(labelIds.Contains));
    }
}
