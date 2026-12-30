using TaskBoard.Contracts;

namespace TaskBoard.Client.Components;

/// <summary>A card, or with no card the end of a list.</summary>
public sealed record DragItem(Guid ListId, CardDto? Card);
