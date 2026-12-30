namespace TaskBoard.Shared.Contracts;

/// <summary>A drag of a Card to another place in its List, or into another List.</summary>
public sealed record MoveCardRequest
{
    /// <summary>The List the Member saw the Card in. The move is refused if the Card is no longer there.</summary>
    public required Guid FromListId { get; init; }

    public required Guid ToListId { get; init; }

    /// <summary>The Card it is to go just above; null for the bottom of the List.</summary>
    public required Guid? AboveCardId { get; init; }
}
