namespace TaskBoard.Client.Features.Board;

/// <summary>Cascaded by the Board page to everything on it.</summary>
/// <param name="reload">Fetches the Board again and redraws it.</param>
public sealed class BoardContext(Func<Task> reload)
{
    /// <summary>Call after changing anything on the Board, so that it shows what the server has.</summary>
    public Task ReloadAsync() => reload();

    /// <summary>A Card to give keyboard focus when it is next drawn, which may be in another List.</summary>
    public Guid? CardToFocus { get; set; }
}
