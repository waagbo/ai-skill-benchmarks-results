namespace TaskBoard.Shared;

public static class CardFilter
{
    public static bool Matches(CardDto card, string? text, IReadOnlyCollection<Guid> labels)
    {
        var wanted = text?.Trim() ?? "";
        var textMatches = wanted.Length == 0
            || card.Title.Contains(wanted, StringComparison.OrdinalIgnoreCase)
            || card.Description.Contains(wanted, StringComparison.OrdinalIgnoreCase);
        return textMatches && (labels.Count == 0 || card.LabelIds.Any(labels.Contains));
    }

    public static BoardDto Apply(BoardDto board, string? text, IReadOnlyCollection<Guid> labels) => board with
    {
        Lists = board.Lists.Select(list => list with { Cards = list.Cards.Where(card => Matches(card, text, labels)).ToList() }).ToList(),
    };
}
