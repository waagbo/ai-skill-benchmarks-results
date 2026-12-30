using TaskBoard.Shared;

namespace TaskBoard.Client;

/// <summary>What a drag zone stands for: a card, or with no card the space below the cards of a list.</summary>
public sealed record DragItem(Guid? Card, Guid List);

public static class BoardMoves
{
    /// <summary>The board as it will look when the server has stored the drag.</summary>
    public static BoardDto Move(BoardDto board, CardDto card, Guid list, Guid? over)
    {
        var moved = card with { Placement = card.Placement + 1 };
        return board with
        {
            Lists =
            [
                .. board.Lists.Select(l =>
                {
                    if (l.Id != list)
                    {
                        return l with { Cards = [.. l.Cards.Where(c => c.Id != card.Id)] };
                    }

                    var cards = l.Cards.ToDictionary(c => c.Id);
                    cards[card.Id] = moved;
                    var order = CardOrder.Drop([.. l.Cards.Select(c => c.Id)], card.Id, over);
                    return l with { Cards = [.. order.Select(id => cards[id])] };
                }),
            ],
        };
    }
}
