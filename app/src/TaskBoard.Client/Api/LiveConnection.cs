using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.SignalR.Client;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Client.Api;

/// <summary>
/// The live-update connection of this page of the browser. Started once somebody is signed in, it is kept for as long
/// as the page is open, and made again at short intervals after it drops. It also sends the page to sign-in when the
/// User has signed out elsewhere.
/// </summary>
public sealed class LiveConnection(ApiClient api, NavigationManager navigation)
{
    private static readonly TimeSpan RetryAfter = TimeSpan.FromSeconds(2);

    private Task? running;

    /// <summary>
    /// The Board with this id has changed; or, with null, any Board may have, while there was no connection.
    /// </summary>
    public event Action<Guid?>? BoardChanged;

    public void Start() => running ??= KeepConnectedAsync();

    private async Task KeepConnectedAsync()
    {
        await using var connection = new HubConnectionBuilder()
            .WithUrl(navigation.ToAbsoluteUri(LiveUpdatesContract.Path.TrimStart('/')))
            .Build();
        connection.On<Guid>(LiveUpdatesContract.BoardChanged, boardId => BoardChanged?.Invoke(boardId));
        connection.On(LiveUpdatesContract.CheckSession, CheckSessionAsync);
        var closed = new TaskCompletionSource();
        connection.Closed += _ =>
        {
            closed.TrySetResult();
            return Task.CompletedTask;
        };

        while (true)
        {
            closed = new();
            try
            {
                await connection.StartAsync();
                BoardChanged?.Invoke(null);
                await closed.Task;
            }
            catch (Exception) // The server is away, or refuses the connection.
            {
                await CheckSessionAsync();
            }

            await Task.Delay(RetryAfter);
        }
    }

    private async Task CheckSessionAsync()
    {
        try
        {
            if (await api.GetCurrentUserAsync() is null)
                navigation.NavigateTo("sign-in", forceLoad: true);
        }
        catch (HttpRequestException)
        {
            // The server is away: the next try at connecting asks again.
        }
    }
}
