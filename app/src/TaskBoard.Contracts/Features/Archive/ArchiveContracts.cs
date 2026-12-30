namespace TaskBoard.Contracts.Archive;

/// <param name="ListId">The List the Card was in.</param>
/// <param name="ListRemoved">That List is gone, so restoring needs another one.</param>
public sealed record ArchivedCard(Guid Id, string Title, Guid ListId, string ListName, bool ListRemoved);

/// <param name="ListId">Where to put the Card if its old List is gone; ignored otherwise.</param>
public sealed record RestoreCardRequest(Guid? ListId);
