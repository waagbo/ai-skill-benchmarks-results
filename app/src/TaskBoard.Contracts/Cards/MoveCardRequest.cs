namespace TaskBoard.Contracts.Cards;

/// <summary>
/// Puts a card in <paramref name="ToListId"/>, just before <paramref name="BeforeCardId"/> or, without one, at the
/// end. <paramref name="FromListId"/> is the list the mover saw the card in.
/// </summary>
public sealed record MoveCardRequest(Guid FromListId, Guid ToListId, Guid? BeforeCardId);
