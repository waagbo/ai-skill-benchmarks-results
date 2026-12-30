using System.Net;
using System.Net.Sockets;

namespace TaskBoard.IntegrationTests;

/// <summary>Sits between the application and PostgreSQL, to take the database away and give it back.</summary>
public sealed class FaultyNetwork : IAsyncDisposable
{
    private readonly string _host;
    private readonly int _port;
    private readonly List<TcpClient> _connections = [];
    private readonly CancellationTokenSource _stop = new();
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private volatile bool _down;
    private volatile bool _silent;

    public FaultyNetwork(string connectionString)
    {
        var target = new Npgsql.NpgsqlConnectionStringBuilder(connectionString);
        (_host, _port) = (target.Host!, target.Port);
        _listener.Start();
        target.Host = "127.0.0.1";
        target.Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        ConnectionString = target.ConnectionString;
        _ = AcceptAsync();
    }

    public string ConnectionString { get; }

    /// <summary>Connections break and new ones are closed at once.</summary>
    public void Down()
    {
        _down = true;
        lock (_connections)
        {
            _connections.ForEach(c => c.Close());
            _connections.Clear();
        }
    }

    /// <summary>Connections stay open but nothing comes through: the database never answers.</summary>
    public void Silent() => _silent = true;

    public void Up() => (_down, _silent) = (false, false);

    private async Task AcceptAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            var client = await _listener.AcceptTcpClientAsync(_stop.Token);
            if (_down)
            {
                client.Close();
                continue;
            }

            var server = new TcpClient();
            await server.ConnectAsync(_host, _port, _stop.Token);
            lock (_connections)
            {
                _connections.Add(client);
                _connections.Add(server);
            }

            _ = ForwardAsync(client, server);
            _ = ForwardAsync(server, client);
        }
    }

    private async Task ForwardAsync(TcpClient from, TcpClient to)
    {
        var buffer = new byte[16 * 1024];
        try
        {
            int read;
            while ((read = await from.GetStream().ReadAsync(buffer, _stop.Token)) > 0)
            {
                while (_silent)
                {
                    await Task.Delay(50, _stop.Token);
                }

                await to.GetStream().WriteAsync(buffer.AsMemory(0, read), _stop.Token);
            }
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException or InvalidOperationException or OperationCanceledException or SocketException)
        {
            // The connection ended.
        }
        finally
        {
            from.Close();
            to.Close();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        _listener.Stop();
        Down();
        _stop.Dispose();
    }
}
