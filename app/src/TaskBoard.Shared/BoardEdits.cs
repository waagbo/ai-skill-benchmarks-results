namespace TaskBoard.Shared;

/// <summary>Changes to a board as the browser holds it, made without asking the server again.</summary>
public static class BoardEdits
{
    public static CardDto? Card(this BoardDto board, Guid cardId) =>
        board.Lists.SelectMany(l => l.Cards).FirstOrDefault(c => c.Id == cardId);

    public static BoardDto Move(this BoardDto board, Guid cardId, CardMove move)
    {
        var card = board.Card(cardId)! with { ListId = move.ListId };
        return board with
        {
            Lists = board.Lists.Select(list =>
            {
                var others = list.Cards.Where(c => c.Id != cardId);
                return list with
                {
                    Cards = list.Id == move.ListId ? Ordering.Insert(others, card, move.Index).ToArray() : others.ToArray(),
                };
            }).ToArray(),
        };
    }

    public static BoardDto Replace(this BoardDto board, CardDto card) => board with
    {
        Lists = board.Lists.Select(list => list with
        {
            Cards = list.Cards.Select(c => c.Id == card.Id ? card : c).ToArray(),
        }).ToArray(),
    };
}
