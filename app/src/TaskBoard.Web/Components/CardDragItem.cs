namespace TaskBoard.Web.Components;

/// <summary>
/// A drop target on the board. A null <see cref="CardId"/> means "the end of the list".
/// </summary>
public sealed record CardDragItem(Guid? CardId, Guid ListId);
