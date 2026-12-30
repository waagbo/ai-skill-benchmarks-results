namespace TaskBoard.Rules.Filter;

/// <summary>
/// Which Cards a Member wants to see: those whose title or description holds the text and that carry any of the
/// selected Labels. An empty part does not restrict.
/// </summary>
public sealed record CardFilter(string Text, IReadOnlySet<Guid> LabelIds)
{
    public static CardFilter None { get; } = new("", new HashSet<Guid>());

    /// <summary>The same filter with a Label selected, or no longer selected.</summary>
    public CardFilter Toggle(Guid labelId)
    {
        var selected = LabelIds.ToHashSet();
        if (!selected.Remove(labelId))
        {
            selected.Add(labelId);
        }

        return this with { LabelIds = selected };
    }

    public bool Matches(string title, string description, IEnumerable<Guid> labelIds)
    {
        var text = Text.Trim();
        return (title.Contains(text, StringComparison.OrdinalIgnoreCase) || description.Contains(text, StringComparison.OrdinalIgnoreCase))
            && (LabelIds.Count == 0 || labelIds.Any(LabelIds.Contains));
    }
}
