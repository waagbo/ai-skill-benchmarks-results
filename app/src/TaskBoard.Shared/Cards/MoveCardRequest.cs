namespace TaskBoard.Shared.Cards;

/// <summary>A drag of a Card.</summary>
/// <param name="ListId">The List it was dropped in.</param>
/// <param name="BeforeCardId">The Card it was dropped in front of, or null for the bottom.</param>
/// <param name="FromListId">The List the Card was seen in when it was dragged.</param>
/// <param name="FromRank">Its rank as seen then. With <paramref name="FromListId"/> it tells whether the Card has been moved since.</param>
public record MoveCardRequest(Guid ListId, Guid? BeforeCardId, Guid FromListId, string FromRank);
