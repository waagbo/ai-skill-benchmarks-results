using TaskBoard.Contracts;

namespace TaskBoard.Client.Services;

public static class BoardEdits
{
    /// <summary>
    /// The board with one card moved, so that a drop shows at once instead of after the server has answered.
    /// Follows the same rules as the server.
    /// </summary>
    public static BoardDto MoveCard(BoardDto board, Guid cardId, Guid listId, Guid? beforeCardId)
    {
        var card = board.Lists.SelectMany(l => l.Cards).FirstOrDefault(c => c.Id == cardId);
        if (card is null || beforeCardId == cardId)
        {
            return board;
        }

        var lists = board.Lists.Select(list =>
        {
            var cards = list.Cards.Where(c => c.Id != cardId).ToList();
            if (list.Id == listId)
            {
                var index = cards.FindIndex(c => c.Id == beforeCardId);
                cards.Insert(index < 0 ? cards.Count : index, card with { MoveCount = card.MoveCount + 1 });
            }

            return list with { Cards = cards };
        });

        return board with { Lists = [.. lists] };
    }
}
