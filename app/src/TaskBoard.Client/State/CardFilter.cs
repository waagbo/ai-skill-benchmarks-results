using TaskBoard.Contracts;

namespace TaskBoard.Client.State;

/// <summary>Which cards the board shows. Lives as long as the page: it is not saved.</summary>
public sealed class CardFilter
{
    private readonly HashSet<Guid> _labels = [];

    public string Text { get; set; } = "";

    public bool IsSelected(Guid label) => _labels.Contains(label);

    public void Toggle(Guid label)
    {
        if (!_labels.Remove(label))
        {
            _labels.Add(label);
        }
    }

    /// <summary>The text must be in the title or description, and any chosen label must be on the card.</summary>
    public bool Matches(CardSummary card)
    {
        var text = Text.Trim();
        var textMatches = text.Length == 0
            || card.Title.Contains(text, StringComparison.OrdinalIgnoreCase)
            || card.Description.Contains(text, StringComparison.OrdinalIgnoreCase);

        return textMatches && (_labels.Count == 0 || card.LabelIds.Any(_labels.Contains));
    }
}
