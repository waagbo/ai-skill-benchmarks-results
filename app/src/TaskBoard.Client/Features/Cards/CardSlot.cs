namespace TaskBoard.Client.Features.Cards;

/// <summary>
/// A place a dragged card can be dropped on: just before <paramref name="CardId"/> or, without one, at the end of
/// the list. The place a card is picked up from is the card's own.
/// </summary>
public sealed record CardSlot(Guid ListId, Guid? CardId);
