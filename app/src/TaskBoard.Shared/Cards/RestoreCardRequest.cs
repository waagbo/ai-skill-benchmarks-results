namespace TaskBoard.Shared.Cards;

/// <param name="ListId">Where to put the Card if its List has been removed. Otherwise not used.</param>
public record RestoreCardRequest(Guid? ListId);
