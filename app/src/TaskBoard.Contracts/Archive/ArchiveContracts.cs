namespace TaskBoard.Contracts;

/// <summary>A Card that has been removed from its Board, with the List it was in.</summary>
/// <param name="ListRemoved">The List is gone too, so restoring takes another one.</param>
public sealed record ArchivedCard(Guid Id, string Title, Guid ListId, string ListName, bool ListRemoved);

/// <param name="ListId">
/// Where to put the Card if its old List has been removed. While the old List is there, the Card goes back to it.
/// </param>
public sealed record RestoreCardRequest(Guid? ListId);
