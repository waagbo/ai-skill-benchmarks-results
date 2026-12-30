using TaskBoard.Shared;

namespace TaskBoard.Client.Boards;

/// <summary>
/// A drag that the server has not yet stored. The card lands in the list before <see cref="BeforeCardId"/>, or at the
/// bottom. <see cref="PlaceVersion"/> is the one the card had when it was dragged.
/// </summary>
public sealed record Drop(Guid CardId, Guid ListId, Guid? BeforeCardId, int PlaceVersion)
{
    /// <summary>The board with the card where it was dropped. A board without the card stays as it is.</summary>
    public BoardDto ApplyTo(BoardDto board)
    {
        if (board.Lists.SelectMany(l => l.Cards).FirstOrDefault(c => c.Id == CardId) is not { } found)
        {
            return board;
        }

        var card = found with { PlaceVersion = PlaceVersion + 1 };
        return board with
        {
            Lists = [.. board.Lists.Select(list =>
            {
                var cards = list.Cards.Where(c => c.Id != CardId).ToList();
                if (list.Id == ListId)
                {
                    var at = cards.FindIndex(c => c.Id == BeforeCardId);
                    cards.Insert(at < 0 ? cards.Count : at, card);
                }

                return list with { Cards = cards };
            })],
        };
    }
}
