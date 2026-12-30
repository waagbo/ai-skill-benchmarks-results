using TaskBoard.Client.Components.Boards;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Client.Components.Cards;

/// <summary>What a dragged Card can be over: a Card, or with no <see cref="CardId"/> the rest of a List.</summary>
public sealed record CardSpot(Guid ListId, Guid? CardId);

/// <summary>The drag of a Card under way on the open Board, for the Lists to show where it will land.</summary>
public sealed class CardDrag(OpenBoard board)
{
    private IDisposable? held;

    /// <summary>Where the dragged Card was picked up; null when no Card is dragged.</summary>
    public CardSpot? From { get; private set; }

    /// <summary>What the pointer is over; null outside every List.</summary>
    public CardSpot? Over { get; set; }

    /// <summary>The Board waits, as it is, until the Card is put down.</summary>
    public void PickUp(CardSpot from)
    {
        PutDown();
        held = board.Hold();
        (From, Over) = (from, from);
    }

    public void PutDown()
    {
        (From, Over) = (null, null);
        held?.Dispose();
        held = null;
    }

    /// <summary>
    /// The Card the dragged one goes just above if dropped on this spot; null for the bottom of the List.
    /// </summary>
    public Guid? AboveIfDroppedOn(CardSpot spot) =>
        spot.CardId is { } target
            ? CardPlacement.AboveWhenDroppedOn(
                [.. board.CardsIn(spot.ListId).Select(card => card.Id)], From!.CardId!.Value, target,
                board.Filter.IsOn)
            : null;

    /// <summary>The Card is the dragged one, and would stay where it is if dropped now.</summary>
    public bool IsHome(Guid cardId) => From?.CardId == cardId && (Over is null || Over.CardId == cardId);

    /// <summary>The Card is the dragged one, and the pointer is over another place.</summary>
    public bool IsAway(Guid cardId) => From?.CardId == cardId && !IsHome(cardId);

    public bool LandsAbove(CardSpot card) => IsOverAnother(card) && AboveIfDroppedOn(card) == card.CardId;

    public bool LandsBelow(CardSpot card) => IsOverAnother(card) && AboveIfDroppedOn(card) != card.CardId;

    public bool LandsAtBottomOf(Guid listId) => From is not null && Over == new CardSpot(listId, null);

    private bool IsOverAnother(CardSpot card) => From is not null && Over == card && card.CardId != From.CardId;
}
