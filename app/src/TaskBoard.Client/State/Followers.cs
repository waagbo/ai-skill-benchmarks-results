namespace TaskBoard.Client.State;

/// <summary>Open windows with data of their own, to be fetched again when the board has changed.</summary>
public sealed class Followers
{
    private readonly List<Func<Task<bool>>> _refreshers = [];

    /// <summary><paramref name="refresh"/> answers false if it did not get through, to be asked again.</summary>
    public IDisposable Follow(Func<Task<bool>> refresh)
    {
        _refreshers.Add(refresh);
        return new Following(() => _refreshers.Remove(refresh));
    }

    public async Task<bool> RefreshAsync()
    {
        var all = true;
        foreach (var refresh in _refreshers.ToArray()) // a window may close while another is asking
        {
            all &= await refresh();
        }

        return all;
    }

    private sealed class Following(Action stop) : IDisposable
    {
        public void Dispose() => stop();
    }
}
