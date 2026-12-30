using TaskBoard.Shared.Cards;

namespace TaskBoard.Shared.Filtering;

/// <summary>What narrows the Cards shown on a Board. It hides Cards, it does not change them.</summary>
public record CardFilter
{
    private IReadOnlySet<Guid> LabelIds { get; init; } = new HashSet<Guid>();

    /// <summary>Looked for in title and description, ignoring case and surrounding spaces.</summary>
    public string Text { get; init; } = "";

    public bool Selects(Guid labelId) => LabelIds.Contains(labelId);

    /// <returns>The filter with the Label selected, or no longer selected if it was.</returns>
    public CardFilter Toggle(Guid labelId)
    {
        var labels = LabelIds.ToHashSet();
        if (!labels.Remove(labelId))
            labels.Add(labelId);
        return this with { LabelIds = labels };
    }

    /// <summary>A Card needs the text and, when any are selected, at least one of the Labels.</summary>
    public bool Matches(CardSummary card)
    {
        var text = Text.Trim();
        return (LabelIds.Count == 0 || card.LabelIds.Any(Selects)) && (Has(card.Title) || Has(card.Description));

        bool Has(string field) => field.Contains(text, StringComparison.OrdinalIgnoreCase);
    }
}
