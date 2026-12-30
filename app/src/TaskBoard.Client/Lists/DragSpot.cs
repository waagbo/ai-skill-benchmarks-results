namespace TaskBoard.Client.Lists;

/// <summary>Something a card can be dropped on: a card, or a list itself when <paramref name="CardId"/> is null.</summary>
public sealed record DragSpot(Guid ListId, Guid? CardId);
