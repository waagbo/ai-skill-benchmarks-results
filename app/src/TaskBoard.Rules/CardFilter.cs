namespace TaskBoard.Rules;

/// <summary>
/// Which Cards of a Board to show: those with the text in their title or description, ignoring case and the spaces
/// around it, and with any of the Labels. Where both are asked for, a Card must match both.
/// </summary>
public sealed record CardFilter(string Text, IReadOnlySet<Guid> LabelIds)
{
    /// <summary>Asks for nothing, so shows every Card: how a Board opens.</summary>
    public static CardFilter None { get; } = new("", new HashSet<Guid>());

    public bool Matches(string title, string description, IEnumerable<Guid> labelIds)
    {
        var text = Text.Trim();
        return (title.Contains(text, StringComparison.OrdinalIgnoreCase)
                || description.Contains(text, StringComparison.OrdinalIgnoreCase))
            && (LabelIds.Count == 0 || labelIds.Any(LabelIds.Contains));
    }
}
