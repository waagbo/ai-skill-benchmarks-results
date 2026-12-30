namespace TaskBoard.Client.Services;

/// <summary>A place cards can be dragged from or onto: a card, or a list as a whole (no card id).</summary>
public sealed record CardSlot(Guid ListId, Guid? CardId);

/// <summary>Where a dragged card would end up: in a list, in front of or behind a card, or at the end.</summary>
public sealed record DropPreview(Guid ListId, Guid? CardId, bool After);
