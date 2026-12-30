using Microsoft.JSInterop;

namespace TaskBoard.Client;

/// <summary>
/// The few things that only the browser can tell or do, through <c>wwwroot/js/page.js</c>: that the person types or
/// clicks, that the tab is back in front, and keeping the screen as the user left it while an update is drawn.
/// </summary>
public sealed class PageEvents(IJSRuntime js) : IAsyncDisposable
{
    private Task<IJSObjectReference>? _module;
    private DotNetObjectReference<PageEvents>? _self;

    /// <summary>The person typed or clicked.</summary>
    public event Action? Used;

    /// <summary>Nothing is being dragged: a drag ended, or a pointer button went down.</summary>
    public event Action? DragFinished;

    /// <summary>The tab came back to the front.</summary>
    public event Action? Shown;

    // An import that failed, such as while the server was away, is tried again.
    private Task<IJSObjectReference> Module => _module is null or { IsFaulted: true }
        ? _module = js.InvokeAsync<IJSObjectReference>("import", "./js/page.js").AsTask()
        : _module;

    public async Task ListenAsync()
    {
        if (_self is null)
        {
            _self = DotNetObjectReference.Create(this);
            await (await Module).InvokeVoidAsync("listen", _self);
        }
    }

    [JSInvokable]
    public void Typed() => Used?.Invoke();

    [JSInvokable]
    public void Pressed()
    {
        DragFinished?.Invoke();
        Used?.Invoke();
    }

    /// <summary>Also for a drag whose element an update has taken off the page.</summary>
    [JSInvokable]
    public void DragEnded() => DragFinished?.Invoke();

    [JSInvokable]
    public void ToFront() => Shown?.Invoke();

    /// <summary>Notes what has the focus and what is open, before an update of someone else's change is drawn.</summary>
    public async Task HoldAsync() => await (await Module).InvokeVoidAsync("hold");

    /// <summary>Gives back the focus and opens again what drawing the update closed.</summary>
    public async Task ReleaseAsync() => await (await Module).InvokeVoidAsync("release");

    /// <summary>Makes the fields below the selector show their values: a typed-in field does not by itself.</summary>
    public async Task SyncFieldsAsync(string selector) => await (await Module).InvokeVoidAsync("syncFields", selector);

    /// <summary>A Fluent dropdown cannot take the focus itself: the control inside it does.</summary>
    public async Task FocusControlAsync(string selector) => await (await Module).InvokeVoidAsync("focusControl", selector);

    public async ValueTask DisposeAsync()
    {
        _self?.Dispose();
        if (_module is { IsCompletedSuccessfully: true })
        {
            try
            {
                await _module.Result.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                // The page is gone, and the module with it.
            }
        }
    }
}
