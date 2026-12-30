namespace TaskBoard.Domain;

/// <summary>Which Cards of a Board are shown.</summary>
/// <param name="Text">Looked for in the title and the description, ignoring case.</param>
/// <param name="LabelIds">A Card with any of these is shown; none selected shows every Card.</param>
public sealed record CardFilter(string Text, IReadOnlyCollection<Guid> LabelIds)
{
    /// <summary>A filter that shows everything.</summary>
    public static CardFilter None { get; } = new("", []);

    /// <summary>Whether it can hide anything.</summary>
    public bool IsActive => !string.IsNullOrWhiteSpace(Text) || LabelIds.Count > 0;

    public bool Matches(string title, string description, IEnumerable<Guid> cardLabelIds)
    {
        var text = Text.Trim();
        return (Contains(title, text) || Contains(description, text))
            && (LabelIds.Count == 0 || cardLabelIds.Any(LabelIds.Contains));
    }

    private static bool Contains(string value, string text) => value.Contains(text, StringComparison.OrdinalIgnoreCase);
}
