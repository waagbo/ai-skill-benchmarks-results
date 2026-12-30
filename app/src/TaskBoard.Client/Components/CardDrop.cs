namespace TaskBoard.Client.Components;

/// <summary>A card dragged from one place to another. The indexes count visible cards only.</summary>
public sealed record CardDrop(Guid FromListId, int OldIndex, Guid ToListId, int NewIndex);
