using System.Collections.Immutable;
using TaskBoard.Shared.Api;

namespace TaskBoard.Shared.Rules;

/// <summary>What the cards of a board are narrowed by.</summary>
/// <param name="Text">What the title or the description has to hold, in any case of the letters.</param>
/// <param name="LabelIds">The selected labels.</param>
public sealed record CardFilter(string Text, ImmutableHashSet<Guid> LabelIds)
{
    /// <summary>Nothing narrowed: every card shows.</summary>
    public static readonly CardFilter None = new("", []);

    /// <summary>Whether the filter can hide a card at all.</summary>
    public bool IsActive => !string.IsNullOrWhiteSpace(Text) || !LabelIds.IsEmpty;

    /// <summary>With the label selected, or no longer selected when it was.</summary>
    public CardFilter Toggle(Guid labelId) =>
        this with { LabelIds = LabelIds.Contains(labelId) ? LabelIds.Remove(labelId) : LabelIds.Add(labelId) };

    public bool Matches(CardSummary card)
    {
        var text = Text.Trim();
        return (LabelIds.IsEmpty || card.Labels.Any(label => LabelIds.Contains(label.Id)))
            && (card.Title.Contains(text, StringComparison.OrdinalIgnoreCase)
                || card.Description.Contains(text, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The board with only the cards that match. It has all its lists.</summary>
    public BoardDetails Apply(BoardDetails board) => !IsActive
        ? board
        : board with { Lists = [.. board.Lists.Select(list => list with { Cards = [.. list.Cards.Where(Matches)] })] };

    /// <summary>
    /// Whether the card already shows at a place of the filtered board: in that list, after the card named or
    /// first. Among all cards that may be another place, past cards that are hidden.
    /// </summary>
    public bool KeepsPlace(BoardDetails board, Guid cardId, Guid listId, Guid? afterCardId)
    {
        var shown = Apply(board).Lists.FirstOrDefault(list => list.Id == listId)?.Cards ?? [];
        var at = Array.FindIndex(shown, card => card.Id == cardId);
        return at >= 0 && (at == 0 ? (Guid?)null : shown[at - 1].Id) == afterCardId;
    }
}
