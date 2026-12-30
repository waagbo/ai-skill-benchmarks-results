using TaskBoard.Shared;

namespace TaskBoard.Client.Components;

/// <summary>A place cards can be dragged from or to: a card, or the end of a list when CardId is null.</summary>
public sealed record DragItem(Guid ListId, Guid? CardId);

/// <summary>What is being dragged and where it would land, to draw the placeholder.</summary>
public sealed class DragState
{
    public DragItem? Source { get; private set; }

    public DragItem? Over { get; private set; }

    public event Action? Changed;

    public bool Start(DragItem? source)
    {
        (Source, Over) = (source, null);
        Changed?.Invoke();
        return true;
    }

    public void Enter(DragItem? target)
    {
        var over = target == Source ? null : target;
        if (over != Over)
        {
            Over = over;
            Changed?.Invoke();
        }
    }

    public void End()
    {
        (Source, Over) = (null, null);
        Changed?.Invoke();
    }

    /// <summary>Whether the dragged card would land after this one: it comes from higher up in the same list.</summary>
    public bool IsBelow(ListDto list, Guid cardId)
    {
        if (Source is not { CardId: { } dragged } || Source.ListId != list.Id)
        {
            return false;
        }

        var ids = list.Cards.Select(card => card.Id).ToList();
        return ids.IndexOf(dragged) < ids.IndexOf(cardId);
    }
}
