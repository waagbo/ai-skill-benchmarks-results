namespace TaskBoard.Shared.Cards;

/// <summary>An Archived Card in the list of a Board's Archived Cards.</summary>
/// <param name="ListName">The List it was in.</param>
/// <param name="ListRemoved">That List has been removed, so restoring needs another one.</param>
public record ArchivedCard(Guid Id, string Title, string ListName, bool ListRemoved);
