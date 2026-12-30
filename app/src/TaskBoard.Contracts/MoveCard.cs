namespace TaskBoard.Contracts.Boards;

/// <summary>
/// A move by dragging. Answered with 409, changing nothing, if the Card to place it before is no longer in
/// the target List.
/// </summary>
/// <param name="ListId">The target List, which may be the one the Card is in.</param>
/// <param name="BeforeCardId">The Card to place it before, or null for the end of the List.</param>
public sealed record MoveCardRequest(Guid ListId, Guid? BeforeCardId);
