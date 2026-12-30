using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using Npgsql;

namespace TaskBoard.IntegrationTests;

/// <summary>Sits between the server and the database, so that a test can cut the line or let it go silent.</summary>
public sealed class TcpRelay : IDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly ConcurrentBag<TcpClient> _connections = [];
    private readonly NpgsqlConnectionStringBuilder _database;

    public TcpRelay(string connectionString)
    {
        _database = new(connectionString);
        var (host, port) = (_database.Host!, _database.Port);
        _listener.Start();
        _ = AcceptAsync(host, port);
    }

    public bool Down { get; private set; }

    /// <summary>Bytes are taken and none passed on.</summary>
    public bool Silent { get; set; }

    public string ConnectionString => new NpgsqlConnectionStringBuilder(_database.ConnectionString)
    {
        Host = "127.0.0.1",
        Port = ((IPEndPoint)_listener.LocalEndpoint).Port,
        SslMode = SslMode.Disable,
        Timeout = 3,
        CommandTimeout = 3,
    }.ConnectionString;

    public void Cut()
    {
        Down = true;
        while (_connections.TryTake(out var connection))
        {
            connection.Dispose();
        }
    }

    public void Repair() => Down = false;

    private async Task AcceptAsync(string host, int port)
    {
        try
        {
            while (true)
            {
                var client = await _listener.AcceptTcpClientAsync();
                if (Down)
                {
                    client.Dispose();
                    continue;
                }

                var server = new TcpClient();
                await server.ConnectAsync(host, port);
                _connections.Add(client);
                _connections.Add(server);
                _ = PumpAsync(client, server);
                _ = PumpAsync(server, client);
            }
        }
        catch (Exception exception) when (exception is SocketException or ObjectDisposedException)
        {
            // The relay was closed.
        }
    }

    private async Task PumpAsync(TcpClient from, TcpClient to)
    {
        var buffer = new byte[16 * 1024];
        try
        {
            int read;
            while ((read = await from.GetStream().ReadAsync(buffer)) > 0)
            {
                if (!Silent)
                {
                    await to.GetStream().WriteAsync(buffer.AsMemory(0, read));
                }
            }
        }
        catch (Exception exception) when (exception is IOException or ObjectDisposedException
            or InvalidOperationException or SocketException)
        {
            // The line was cut.
        }
        finally
        {
            from.Dispose();
            to.Dispose();
        }
    }

    public void Dispose()
    {
        _listener.Stop();
        Cut();
    }
}
