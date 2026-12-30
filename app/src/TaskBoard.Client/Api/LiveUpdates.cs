using System.Net;
using Microsoft.AspNetCore.SignalR.Client;
using TaskBoard.Shared;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Client.Api;

/// <summary>
/// The live connection, held from when this is made until it is disposed, and made again however often it is lost.
/// <c>SignalR</c>'s own reconnecting is not used: it stops after a few attempts and leaves the first one out.
/// </summary>
public sealed class LiveUpdates : IAsyncDisposable
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);

    // A request sent into a network that has gone silent can wait for minutes, long after the network is back.
    private static readonly TimeSpan AttemptLimit = TimeSpan.FromSeconds(10);

    private readonly CancellationTokenSource stopped = new();
    private readonly HubConnection connection;
    private TaskCompletionSource lost = new();

    /// <param name="server">The address of the connection.</param>
    /// <param name="boardChanged">A signal has arrived: the Board with this id has changed.</param>
    /// <param name="connected">Signals may have been missed: the connection is new, or was refused.</param>
    public LiveUpdates(Uri server, Action<Guid> boardChanged, Action connected)
    {
        connection = new HubConnectionBuilder()
            .WithUrl(server, options => options.Headers[ApiHeaders.AntiForgery] = ApiHeaders.AntiForgeryValue)
            .Build();
        connection.On(LiveContract.BoardChanged, boardChanged);
        connection.Closed += _ =>
        {
            lost.TrySetResult();
            return Task.CompletedTask;
        };
        _ = KeepConnectedAsync(connected, stopped.Token);
    }

    private async Task KeepConnectedAsync(Action connected, CancellationToken stop)
    {
        while (!stop.IsCancellationRequested)
        {
            try
            {
                lost = new();
                using var attempt = CancellationTokenSource.CreateLinkedTokenSource(stop);
                attempt.CancelAfter(AttemptLimit);
                await connection.StartAsync(attempt.Token);
                connected();
                await lost.Task.WaitAsync(stop);
            }
            catch (HttpRequestException refusal) when (refusal.StatusCode == HttpStatusCode.Unauthorized)
            {
                connected(); // Reading anything now finds that the session has ended, and goes to sign-in.
            }
            catch (Exception) when (!stop.IsCancellationRequested)
            {
                // The server cannot be reached.
            }
            catch (Exception)
            {
                return; // Disposed while connecting or waiting.
            }

            await Task.Delay(RetryDelay, stop).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await stopped.CancelAsync();
        await connection.DisposeAsync();
    }
}
