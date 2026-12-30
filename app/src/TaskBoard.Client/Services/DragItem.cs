namespace TaskBoard.Client.Services;

/// <summary>What a drop zone stands for: a card, or a whole list.</summary>
public sealed record DragItem(Guid Id, bool IsList);
