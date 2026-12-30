namespace TaskBoard.Client;

/// <summary>What is dragged, or dropped on: a card, or a whole list when there is no card.</summary>
public record DragItem(Guid ListId, Guid? CardId);
