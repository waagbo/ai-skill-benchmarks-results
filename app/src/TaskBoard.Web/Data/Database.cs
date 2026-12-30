using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace TaskBoard.Web.Data;

public static class Database
{
    public static void AddDatabase(this WebApplicationBuilder builder) =>
        builder.Services.AddDbContext<AppDbContext>((services, options) =>
        {
            var connection = new NpgsqlConnectionStringBuilder(services.GetRequiredService<IConfiguration>().GetConnectionString("taskboard"))
            {
                // The client stops waiting after 10 seconds, so the server gives up on the database before that.
                // After a command times out, Npgsql can spend the connect timeout twice more to cancel it: 3 + 2 + 2.
                Timeout = 2,
                CommandTimeout = 3,
                // A query that timed out is dropped with its connection, without waiting for the database to confirm.
                CancellationTimeout = -1,
            };
            // No automatic retries: a repeated change could land after the client has given up on it.
            options.UseNpgsql(connection.ConnectionString);
        });

    /// <summary>Whether the failure is that the database cannot be reached or does not answer, so that trying again can help.</summary>
    public static bool IsUnavailable(Exception exception)
    {
        for (Exception? e = exception; e is not null; e = e.InnerException)
        {
            if (e is PostgresException answered)
            {
                return answered.IsTransient;
            }

            if (e is NpgsqlException or TimeoutException or System.Net.Sockets.SocketException)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Waits for the database, then brings its schema up to date.</summary>
    public static async Task MigrateWhenReachableAsync(this WebApplication app)
    {
        var stopping = app.Lifetime.ApplicationStopping;
        while (true)
        {
            try
            {
                await using var scope = app.Services.CreateAsyncScope();
                var database = scope.ServiceProvider.GetRequiredService<AppDbContext>().Database;
                database.SetCommandTimeout(TimeSpan.FromMinutes(5));
                await database.MigrateAsync(stopping);
                return;
            }
            catch (Exception e) when (IsUnavailable(e))
            {
                app.Logger.LogWarning("The database cannot be reached yet: {Reason}", e.GetBaseException().Message);
                await Task.Delay(TimeSpan.FromSeconds(1), stopping);
            }
        }
    }
}
