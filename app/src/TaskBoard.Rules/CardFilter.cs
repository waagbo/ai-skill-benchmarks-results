using System.Collections.Immutable;

namespace TaskBoard.Rules;

/// <summary>What the visible cards of a board are narrowed to: a text and any number of labels.</summary>
public sealed record CardFilter(string Text)
{
    public static readonly CardFilter None = new("");

    public ImmutableHashSet<Guid> LabelIds { get; private init; } = [];

    /// <summary>The same filter with the label selected, or no longer selected if it was.</summary>
    public CardFilter Toggle(Guid labelId) =>
        this with { LabelIds = LabelIds.Contains(labelId) ? LabelIds.Remove(labelId) : LabelIds.Add(labelId) };

    /// <summary>
    /// A card is visible if the text is in its title or description, ignoring case, and it has any of the selected
    /// labels. An empty text or no selected label leaves that part out.
    /// </summary>
    public bool Matches(string title, string description, IReadOnlyCollection<Guid> cardLabelIds) =>
        (Contains(title) || Contains(description)) && (LabelIds.IsEmpty || cardLabelIds.Any(LabelIds.Contains));

    private bool Contains(string field) => field.Contains(Text, StringComparison.OrdinalIgnoreCase);
}
