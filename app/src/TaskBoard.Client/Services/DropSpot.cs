namespace TaskBoard.Client.Services;

/// <summary>Where a card can be dropped: on a card, or below the cards of a list.</summary>
public record DropSpot(Guid ListId, Guid? CardId);
