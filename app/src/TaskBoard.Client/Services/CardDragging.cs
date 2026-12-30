using Microsoft.JSInterop;

namespace TaskBoard.Client.Services;

/// <summary>Where a dragged card would land: in a list, after the card named or first.</summary>
public sealed record DropSpot(Guid ListId, Guid? AfterCardId);

/// <summary>One drag, while it is under way.</summary>
/// <param name="Height">How tall the dragged card is, for the place kept free for it.</param>
/// <param name="Spot">Where the card would land, or null when the pointer is not over a list.</param>
public sealed record ActiveDrag(Guid CardId, double Height, DropSpot? Spot);

/// <summary>Dragging cards on the board on the screen: what card-drag.js says is dragged and where it would land.</summary>
/// <param name="drop">Moves a card to a place in a list, after the card named or first.</param>
/// <param name="changed">Draws the board again.</param>
public sealed class CardDragging(Action<Guid, Guid, Guid?> drop, Action changed) : IAsyncDisposable
{
    private DotNetObjectReference<CardDragging>? _reference;
    private IJSObjectReference? _watch;

    /// <summary>The drag under way, or null.</summary>
    public ActiveDrag? Active { get; private set; }

    public async Task WatchAsync(IJSRuntime js)
    {
        _reference = DotNetObjectReference.Create(this);
        try
        {
            _watch = await js.InvokeAsync<IJSObjectReference>("cardDrag.watch", _reference);
        }
        catch (JSException)
        {
            // Without the script, when it did not arrive with the app, cards cannot be dragged.
        }
    }

    // Draws nothing: a browser may give up a drag whose card changes its place while the drag starts.
    [JSInvokable]
    public void Start(Guid cardId, double height) => Active = new(cardId, height, Spot: null);

    [JSInvokable]
    public void Over(Guid? listId, Guid? afterCardId)
    {
        if (Active is { } drag)
        {
            Active = drag with { Spot = listId is { } list ? new(list, afterCardId) : null };
            changed();
        }
    }

    // The End that follows draws the board with the card in its new place.
    [JSInvokable]
    public void Drop(Guid listId, Guid? afterCardId)
    {
        if (Active is { } drag)
        {
            drop(drag.CardId, listId, afterCardId);
        }
    }

    [JSInvokable]
    public void End()
    {
        Active = null;
        changed();
    }

    public async ValueTask DisposeAsync()
    {
        if (_watch is not null)
        {
            await _watch.InvokeVoidAsync("stop");
            await _watch.DisposeAsync();
        }

        _reference?.Dispose();
    }
}
