namespace TaskBoard.Client.Services;

/// <summary>What is dragged, or dropped on: a card, or the end of a list when there is no card.</summary>
public record DragItem(Guid ListId, Guid? CardId);
