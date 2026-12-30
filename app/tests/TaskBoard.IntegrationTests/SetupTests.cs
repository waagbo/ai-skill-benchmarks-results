using Npgsql;

namespace TaskBoard.IntegrationTests;

public sealed class SetupTests(AppFixture app)
{
    [Theory]
    [InlineData("Production", false)]
    [InlineData("Development", true)]
    public async Task Only_Development_builds_and_seeds_an_empty_database(string environment, bool builds)
    {
        var cancellation = TestContext.Current.CancellationToken;
        var database = $"empty_{Guid.NewGuid():N}";
        await ExecuteAsync(app.ConnectionString, $"CREATE DATABASE {database}");
        var empty = new NpgsqlConnectionStringBuilder(app.ConnectionString) { Database = database }.ConnectionString;

        await using var server = new WebServer(empty, environment: environment);
        using var _ = server.CreateClient();

        var tables = await ExecuteAsync(empty, "SELECT count(*) FROM pg_tables WHERE schemaname = 'public'");
        Assert.Equal(builds, (long)tables! > 0);
        if (builds)
        {
            Assert.Equal(4L, await ExecuteAsync(empty, """SELECT count(*) FROM "AspNetUsers" """));
        }

        async Task<object?> ExecuteAsync(string connectionString, string sql)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellation);
            await using var command = new NpgsqlCommand(sql, connection);
            return await command.ExecuteScalarAsync(cancellation);
        }
    }

    [Fact]
    public async Task Servers_that_start_at_once_build_and_seed_one_after_another()
    {
        var cancellation = TestContext.Current.CancellationToken;
        for (var round = 0; round < 3; round++)
        {
            var database = $"empty_{Guid.NewGuid():N}";
            await using (var connection = new NpgsqlConnection(app.ConnectionString))
            {
                await connection.OpenAsync(cancellation);
                await using var command = new NpgsqlCommand($"CREATE DATABASE {database}", connection);
                await command.ExecuteNonQueryAsync(cancellation);
            }

            var empty = new NpgsqlConnectionStringBuilder(app.ConnectionString) { Database = database }.ConnectionString;
            List<WebServer> servers = [.. Enumerable.Range(0, 4).Select(_ => new WebServer(empty))];
            try
            {
                await Task.WhenAll(servers.Select(server => Task.Run(() => server.CreateClient(), cancellation)));
            }
            finally
            {
                foreach (var server in servers)
                {
                    await server.DisposeAsync();
                }
            }
        }
    }
}
