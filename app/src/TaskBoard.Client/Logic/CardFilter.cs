using TaskBoard.Contracts;

namespace TaskBoard.Client.Logic;

/// <summary>
/// A card is visible when its title or description contains the text, and it has at least one
/// of the chosen labels. An empty part of the filter lets every card through.
/// </summary>
public sealed record CardFilter(string Text, IReadOnlySet<Guid> LabelIds)
{
    public static CardFilter None { get; } = new("", new HashSet<Guid>());

    public bool IsActive => Text.Trim().Length > 0 || LabelIds.Count > 0;

    public bool Matches(CardSummaryDto card)
    {
        var text = Text.Trim();
        var matchesText = text.Length == 0
            || card.Title.Contains(text, StringComparison.OrdinalIgnoreCase)
            || card.Description.Contains(text, StringComparison.OrdinalIgnoreCase);
        var matchesLabel = LabelIds.Count == 0 || card.LabelIds.Any(LabelIds.Contains);
        return matchesText && matchesLabel;
    }

    public CardFilter Toggle(Guid labelId)
    {
        var labels = new HashSet<Guid>(LabelIds);
        if (!labels.Remove(labelId))
        {
            labels.Add(labelId);
        }

        return this with { LabelIds = labels };
    }
}
