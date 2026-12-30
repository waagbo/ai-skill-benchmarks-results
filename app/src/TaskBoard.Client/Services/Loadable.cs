namespace TaskBoard.Client.Services;

/// <summary>
/// The data of one screen. Show it with <c>LoadView</c>, and pass <see cref="LoadAsync"/> to
/// <see cref="ApiClient.ChangeAsync"/> as the reload.
/// </summary>
public sealed class Loadable<T>(Func<Task<ApiResult<T>>> load)
{
    public event Action? Changed;

    private int _turn;

    /// <summary>
    /// The last good answer. A later failure keeps it, so typed input on the screen survives. An answer
    /// that there is nothing here takes it away: what can no longer be seen must not stay on the screen.
    /// </summary>
    public T? Value { get; private set; }

    /// <summary>Why the last load failed, or null.</summary>
    public ApiStatus? Error { get; private set; }

    public async Task LoadAsync()
    {
        var turn = ++_turn;
        Error = null;
        Changed?.Invoke();

        var result = await load();
        if (turn != _turn)
        {
            // A later load is under way: an older answer must not come on top of a newer one.
            return;
        }

        if (result.IsOk)
        {
            Value = result.Value;
        }
        else
        {
            Error = result.Status;
            if (result.Status == ApiStatus.NotFound)
            {
                Value = default;
            }
        }

        Changed?.Invoke();
    }
}
