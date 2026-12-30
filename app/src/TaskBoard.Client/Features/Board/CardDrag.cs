using Microsoft.FluentUI.AspNetCore.Components;

namespace TaskBoard.Client.Features.Board;

/// <summary>A place a Card can be dragged from or to: before a Card, or, without one, the end of the List.</summary>
public sealed record CardSlot(Guid ListId, Guid? CardId);

/// <summary>The drag in progress on a Board, shared by all its Lists.</summary>
/// <param name="redraw">Redraws the Lists.</param>
/// <param name="move">Moves a Card to a slot.</param>
public sealed class CardDrag(Action redraw, Func<Guid, CardSlot, Task> move)
{
    private CardSlot? _source;
    private CardSlot? _landing;
    private bool _overSlot;

    public FluentDragGroup<CardSlot> Group { get; } = new();

    public bool IsDragged(Guid cardId) => _source?.CardId == cardId;

    /// <summary>Whether to show, at this slot, that the dragged Card will land there.</summary>
    public bool IsLandingAt(CardSlot slot) => _landing == slot;

    public void Start(CardSlot source)
    {
        _source = source;
        redraw();
    }

    public void Over(CardSlot slot)
    {
        _overSlot = true;
        if (_source is not null)
        {
            // Over itself the Card would not move.
            Land(slot == _source ? null : slot);
        }
    }

    /// <summary>Called after <see cref="Over"/>, as the event bubbles up, and on its own anywhere else.</summary>
    public void OverBoard()
    {
        if (!_overSlot)
        {
            Land(null);
        }

        _overSlot = false;
    }

    public Task DropAsync(CardSlot target)
    {
        var source = _source;
        End();
        return source?.CardId is { } card && target != source ? move(card, target) : Task.CompletedTask;
    }

    public void End()
    {
        if (_source is null && _landing is null)
        {
            return;
        }

        _source = _landing = null;
        redraw();
    }

    private void Land(CardSlot? slot)
    {
        if (_landing != slot)
        {
            _landing = slot;
            redraw();
        }
    }
}
