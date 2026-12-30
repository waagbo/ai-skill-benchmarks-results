using System.Net.Http.Json;
using System.Threading.Channels;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using TaskBoard.Shared;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Api.Tests.Infrastructure;

/// <summary>
/// The live-update connection, made as the browser app makes it: a WebSocket, signed in by the cookie. What it
/// hears is kept in order, each message as the Board's id, or null for <c>CheckSession</c>.
/// </summary>
public sealed class LiveClient : IAsyncDisposable
{
    private readonly Channel<Guid?> heard = Channel.CreateUnbounded<Guid?>();
    private readonly HubConnection connection;

    private LiveClient(TaskBoardApp app, string? cookie)
    {
        connection = new HubConnectionBuilder()
            .WithUrl(new Uri($"https://localhost{LiveUpdatesContract.Path}"), options =>
            {
                options.Transports = HttpTransportType.WebSockets;
                options.HttpMessageHandlerFactory = _ => app.Server.CreateHandler();
                if (cookie is not null)
                    options.Headers["Cookie"] = cookie;
                options.WebSocketFactory = async (context, cancel) =>
                {
                    var sockets = app.Server.CreateWebSocketClient();
                    if (cookie is not null)
                        sockets.ConfigureRequest = request => request.Headers.Cookie = cookie;
                    return await sockets.ConnectAsync(context.Uri, cancel);
                };
            })
            .Build();
        connection.On<Guid>(LiveUpdatesContract.BoardChanged, boardId => { heard.Writer.TryWrite(boardId); });
        connection.On(LiveUpdatesContract.CheckSession, () => { heard.Writer.TryWrite(null); });
    }

    /// <summary>A connection of the User's own, or of nobody signed in.</summary>
    public static async Task<LiveClient> ConnectAsync(TaskBoardApp app, UserDto? user)
    {
        var client = new LiveClient(app, user is null ? null : await CookieAsync(app, user));
        await client.connection.StartAsync(TestContext.Current.CancellationToken);
        return client;
    }

    /// <summary>The next message heard, which must come within 5 seconds.</summary>
    public async Task<Guid?> NextAsync()
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        return await heard.Reader.ReadAsync(timeout.Token);
    }

    public ValueTask DisposeAsync() => connection.DisposeAsync();

    private static async Task<string> CookieAsync(TaskBoardApp app, UserDto user)
    {
        var http = app.CreateDefaultClient(new Uri("https://localhost"));
        http.DefaultRequestHeaders.Add(ApiHeaders.AntiForgery, ApiHeaders.AntiForgeryValue);
        var response = await http.PostAsJsonAsync("/api/session", new SignInRequest(user.Email, TaskBoardApp.Password));
        response.EnsureSuccessStatusCode();
        return string.Join("; ", response.Headers.GetValues("Set-Cookie").Select(cookie => cookie.Split(';')[0]));
    }
}
