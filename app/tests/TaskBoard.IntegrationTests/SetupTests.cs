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
            Assert.Equal(3L, await ExecuteAsync(empty, """SELECT count(*) FROM "AspNetUsers" """));
        }

        async Task<object?> ExecuteAsync(string connectionString, string sql)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellation);
            await using var command = new NpgsqlCommand(sql, connection);
            return await command.ExecuteScalarAsync(cancellation);
        }
    }
}
