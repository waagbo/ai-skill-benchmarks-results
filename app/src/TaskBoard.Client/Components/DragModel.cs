using TaskBoard.Shared;

namespace TaskBoard.Client.Components;

/// <summary>What a drop zone on the board stands for.</summary>
/// <param name="ListId">The list of the zone.</param>
/// <param name="CardId">The card of the zone, or null for the zone of the list itself.</param>
public sealed record DragItem(Guid ListId, Guid? CardId);

/// <summary>A place on the board where a card can go.</summary>
/// <param name="ListId">The list.</param>
/// <param name="BeforeCardId">The card to go in front of, or null for the end of the list.</param>
public sealed record Placement(Guid ListId, Guid? BeforeCardId);

internal static class CardMoves
{
    /// <summary>
    /// Where a drop puts the card, or null if that is where it is already. A card dropped on a card takes its
    /// place: in front of it, or behind it when the card comes from above in the same list. A card dropped on
    /// the list itself goes to its end.
    /// </summary>
    public static Placement? PlaceFor(BoardDetails board, DragItem source, DragItem target)
    {
        if (source.CardId is not { } cardId || target.CardId == cardId)
        {
            return null;
        }

        var from = board.Lists.FirstOrDefault(l => l.Id == source.ListId);
        var to = board.Lists.FirstOrDefault(l => l.Id == target.ListId);
        if (from is null || to is null || from.Cards.All(c => c.Id != cardId))
        {
            return null;
        }

        var cards = to.Cards.Select(c => c.Id).ToList();
        var current = from.Id == to.Id ? cards.IndexOf(cardId) : -1;
        Guid? before = null;
        if (target.CardId is { } targetId)
        {
            var index = cards.IndexOf(targetId);
            if (index < 0)
            {
                return null;
            }

            before = current >= 0 && current < index
                ? (index + 1 < cards.Count ? cards[index + 1] : null)
                : targetId;
        }

        // In front of the card that follows it now: nothing moves.
        if (current >= 0 && before == (current + 1 < cards.Count ? cards[current + 1] : null))
        {
            return null;
        }

        return new Placement(to.Id, before);
    }

    /// <summary>The board as it looks after the move, to show before the server has answered.</summary>
    public static BoardDetails Apply(BoardDetails board, Guid cardId, Placement place)
    {
        var card = board.Lists.SelectMany(l => l.Cards).Single(c => c.Id == cardId);
        var lists = board.Lists.Select(list =>
        {
            var cards = list.Cards.Where(c => c.Id != cardId).ToList();
            if (list.Id == place.ListId)
            {
                var index = cards.FindIndex(c => c.Id == place.BeforeCardId);
                cards.Insert(index < 0 ? cards.Count : index, card);
            }

            return list with { Cards = cards };
        }).ToList();

        return board with { Lists = lists };
    }
}
