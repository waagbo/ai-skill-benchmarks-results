using System.Net.Http.Json;
using System.Threading.Channels;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using TaskBoard.Shared;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Api.Tests.Infrastructure;

/// <summary>
/// A User with a live connection, as a browser with a Board open has one. It notes each signal that arrives.
/// </summary>
public sealed class Listener : IAsyncDisposable
{
    private readonly Channel<Guid> signals = Channel.CreateUnbounded<Guid>();
    private readonly HubConnection connection;
    private readonly HttpClient browser;
    private Guid ownBoard;

    private Listener(HubConnection connection, HttpClient browser)
    {
        this.connection = connection;
        this.browser = browser;
        // A signal with anything besides the Board's id would not reach this.
        connection.On<Guid>(LiveContract.BoardChanged, board => signals.Writer.TryWrite(board));
    }

    public static async Task<Listener> ConnectAsync(TaskBoardApp app, UserDto user)
    {
        var browser = app.CreateBrowser();
        var signIn = await browser.PostAsJsonAsync("/api/session", new SignInRequest(user.Email, TaskBoardApp.Password));
        var cookie = signIn.EnsureSuccessStatusCode().Headers.GetValues("Set-Cookie").Single().Split(';')[0];
        var listener = new Listener(Connection(app, cookie), browser);
        listener.ownBoard = (await browser.CreateBoardAsync("The listener's own")).Id;
        await listener.connection.StartAsync();
        return listener;
    }

    /// <summary>A live connection, not yet started, with this cookie or with none.</summary>
    public static HubConnection Connection(TaskBoardApp app, string? cookie) => new HubConnectionBuilder()
        .WithUrl(new Uri(new Uri("https://localhost"), LiveContract.Path), options =>
        {
            options.HttpMessageHandlerFactory = _ => app.Server.CreateHandler();
            options.Transports = HttpTransportType.LongPolling; // What the test server can carry.
            options.Headers[ApiHeaders.AntiForgery] = ApiHeaders.AntiForgeryValue;
            if (cookie is not null)
                options.Headers["Cookie"] = cookie;
        })
        .Build();

    /// <summary>
    /// The Boards signalled since this was last asked, one for each signal. Signals arrive in the order they are sent,
    /// so a change to a Board of the listener's own marks the end: nothing has to be waited out.
    /// </summary>
    public async Task<IReadOnlyList<Guid>> HeardAsync()
    {
        await browser.AddListAsync(ownBoard);
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var heard = new List<Guid>();
        while (await signals.Reader.ReadAsync(limit.Token) is var board && board != ownBoard)
            heard.Add(board);
        return heard;
    }

    public ValueTask DisposeAsync() => connection.DisposeAsync();
}
