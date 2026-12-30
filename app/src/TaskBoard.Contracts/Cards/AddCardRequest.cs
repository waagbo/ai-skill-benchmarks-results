namespace TaskBoard.Contracts.Cards;

/// <summary>A new card, which goes to the bottom of the list.</summary>
public sealed record AddCardRequest(Guid ListId, string Title);
