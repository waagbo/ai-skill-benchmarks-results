namespace TaskBoard.Contracts.Boards;

/// <summary>An Archived Card as listed for restoring.</summary>
/// <param name="ListId">The List it was archived from.</param>
/// <param name="ListRemoved">Whether that List is gone, so that restoring needs another one.</param>
public sealed record ArchivedCardDto(Guid Id, string Title, Guid ListId, string ListName, bool ListRemoved);

/// <param name="ListId">
/// The List to restore to if the Card's own List has been removed. Ignored otherwise.
/// </param>
public sealed record RestoreCardRequest(Guid? ListId = null);
