using TaskBoard.Shared.Api;

namespace TaskBoard.Shared.Rules;

/// <summary>A drag shows its result before the server has answered: the board as it will be.</summary>
public static class BoardMove
{
    /// <summary>
    /// The board with the card moved, at the version the move gives it. The same board when the move changes
    /// nothing on it: the card is there already, or what the move names is not on the board.
    /// </summary>
    public static BoardDetails Apply(BoardDetails board, Guid cardId, MoveCardRequest move)
    {
        var card = board.Lists.SelectMany(list => list.Cards).FirstOrDefault(c => c.Id == cardId);
        var target = board.Lists.FirstOrDefault(list => list.Id == move.ListId);
        if (card is null || target is null)
        {
            return board;
        }

        var ids = target.Cards.Select(c => c.Id).ToArray();
        var order = Ordering.PlaceAfter(ids, cardId, move.AfterCardId);
        if (order is null || order.SequenceEqual(ids))
        {
            return board;
        }

        var cards = target.Cards.Where(c => c.Id != cardId)
            .Append(card with { Version = move.Version + 1 })
            .ToDictionary(c => c.Id);
        return board with
        {
            Lists =
            [
                .. board.Lists.Select(list => list with
                {
                    Cards = list.Id == target.Id
                        ? [.. order.Select(id => cards[id])]
                        : [.. list.Cards.Where(c => c.Id != cardId)],
                }),
            ],
        };
    }
}
