namespace TaskBoard.Client.Logic;

/// <summary>A place to drag from or drop on: a card, or a list when <paramref name="CardId"/> is null.</summary>
public sealed record DragItem(Guid? CardId, Guid ListId);
