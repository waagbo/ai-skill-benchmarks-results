using System.Collections.Immutable;

namespace TaskBoard.Shared.Rules;

/// <summary>Which Cards of a Board are shown. The text and the Labels apply together.</summary>
public sealed record CardFilter
{
    /// <summary>
    /// Text to find in the title or description, ignoring case and the spaces around it. Blank finds every Card.
    /// </summary>
    public string Text { get; init; } = "";

    private ImmutableHashSet<Guid> Labels { get; init; } = [];

    /// <summary>Whether Cards can be hidden by it.</summary>
    public bool IsOn => !string.IsNullOrWhiteSpace(Text) || Labels.Count > 0;

    public bool IsSelected(Guid labelId) => Labels.Contains(labelId);

    /// <summary>The filter with the Label switched on, or off if it was on.</summary>
    public CardFilter Toggle(Guid labelId) =>
        this with { Labels = IsSelected(labelId) ? Labels.Remove(labelId) : Labels.Add(labelId) };

    /// <summary>Whether a Card is shown. With several Labels selected, any one of them on the Card will do.</summary>
    public bool Matches(string title, string description, IEnumerable<Guid> labelIds) =>
        MatchesText(title, description) && (Labels.Count == 0 || labelIds.Any(Labels.Contains));

    private bool MatchesText(string title, string description)
    {
        var text = Text.Trim();
        return title.Contains(text, StringComparison.OrdinalIgnoreCase)
            || description.Contains(text, StringComparison.OrdinalIgnoreCase);
    }
}
