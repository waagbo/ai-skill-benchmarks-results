namespace TaskBoard.Client.Components;

/// <summary>A place on the board that takes part in drag and drop: a card, or a whole list when the card is null.</summary>
public sealed record DragItem(Guid ListId, Guid? CardId);

/// <summary>Where the dragged card would land: before or after a card, or at the end of a list when the card is null.</summary>
public sealed record DropPreview(Guid ListId, Guid? CardId, bool After);
