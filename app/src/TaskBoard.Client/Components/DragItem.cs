using TaskBoard.Shared;

namespace TaskBoard.Client.Components;

/// <summary>What a drop zone stands for: a card in a list, or with no card the list itself.</summary>
public record DragItem(Guid ListId, CardDto? Card);
