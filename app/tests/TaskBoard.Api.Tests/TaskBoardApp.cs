using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Npgsql;

[assembly: AssemblyFixture(typeof(TaskBoard.Api.Tests.TaskBoardApp))]
// The tests share one application, and some of them stop its database.
[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace TaskBoard.Api.Tests;

/// <summary>
/// The application as the AppHost starts it, on random ports and with a database that is thrown away
/// afterwards. The development database is never touched.
/// </summary>
public sealed class TaskBoardApp : IAsyncLifetime
{
    public const string Web = "web";

    /// <summary>A second server on the same database, configured as in production, behind a TLS proxy.</summary>
    public const string ProductionWeb = "web-production";

    /// <summary>A production server whose database is empty.</summary>
    public const string UnmigratedWeb = "web-unmigrated";

    public const string UnmigratedDatabase = "unmigrated";

    /// <summary>Shorter than the hour of appsettings.json, so that a test can wait for a renewal.</summary>
    public static readonly TimeSpan RenewAfter = TimeSpan.FromSeconds(2);

    /// <summary>The longest name on the production server, set low: that the setting is read shows there.</summary>
    public const int ProductionNameLength = 12;

    /// <summary>The longest description there, for the same reason.</summary>
    public const int ProductionDescriptionLength = 20;

    public DistributedApplication App { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        using var startup = new CancellationTokenSource(TimeSpan.FromMinutes(4));
        var builder = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.TaskBoard_AppHost>(startup.Token);

        // Without its volume the database is new and empty, and it cannot reach the development data.
        var postgres = builder.Resources.OfType<PostgresServerResource>().Single();
        foreach (var volume in postgres.Annotations.OfType<ContainerMountAnnotation>().ToList())
        {
            postgres.Annotations.Remove(volume);
        }

        var web = builder.Resources.OfType<IResourceWithEnvironment>().Single(resource => resource.Name == Web);
        builder.CreateResourceBuilder(web).WithEnvironment("Session__RenewAfter", RenewAfter.ToString());

        var server = builder.CreateResourceBuilder(postgres);
        var database = builder.CreateResourceBuilder(
            builder.Resources.OfType<PostgresDatabaseResource>().Single(resource => resource.Name == "taskboard"));
        AddProductionServer(builder, ProductionWeb, database)
            .WithEnvironment("Limits__NameLength", ProductionNameLength.ToString())
            .WithEnvironment("Limits__DescriptionLength", ProductionDescriptionLength.ToString());
        AddProductionServer(builder, UnmigratedWeb, server.AddDatabase(UnmigratedDatabase));

        App = await builder.BuildAsync(startup.Token);
        await App.StartAsync(startup.Token);
        await App.ResourceNotifications.WaitForResourceHealthyAsync(Web, startup.Token);
        foreach (var name in new[] { Web, ProductionWeb, UnmigratedWeb })
        {
            await WaitUntilListeningAsync(name, startup.Token);
        }
    }

    public async ValueTask DisposeAsync() => await App.DisposeAsync();

    /// <summary>
    /// Runs the server that the build of "web" made, the way a deployment does: no launch profile,
    /// so the environment is Production unless something says otherwise.
    /// </summary>
    private static IResourceBuilder<ExecutableResource> AddProductionServer(
        IDistributedApplicationBuilder builder, string name, IResourceBuilder<PostgresDatabaseResource> database)
    {
        var project = Path.GetFullPath(Path.Combine(builder.AppHostDirectory, "..", "TaskBoard.Server"));
        var configuration = new DirectoryInfo(AppContext.BaseDirectory).Parent!.Name; // bin/<configuration>/net10.0
        var assembly = Path.Combine(project, "bin", configuration, "net10.0", "TaskBoard.Server.dll");

        return builder.AddExecutable(name, "dotnet", project, assembly)
            .WithHttpEndpoint(env: "ASPNETCORE_HTTP_PORTS")
            .WithReference(database, connectionName: "taskboard")
            // Waits for the build, and for the schema that only the development server makes.
            .WaitFor(builder.CreateResourceBuilder(builder.Resources.Single(resource => resource.Name == Web)))
            .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Production")
            .WithEnvironment("DOTNET_ENVIRONMENT", "Production")
            .WithEnvironment("ASPNETCORE_FORWARDEDHEADERS_ENABLED", "true");
    }

    /// <summary>Waits until the server answers, whatever it answers.</summary>
    public async Task WaitUntilListeningAsync(string resource, CancellationToken cancel)
    {
        using var client = new HttpClient { BaseAddress = App.GetEndpoint(resource, "http") };
        while (true)
        {
            try
            {
                using var answer = await client.GetAsync("/health", cancel);
                return;
            }
            catch (HttpRequestException)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(250), cancel);
            }
        }
    }

    /// <summary>Looks into the database, or changes it to stand for time that a test cannot wait for.</summary>
    public async Task<object?> SqlAsync(string sql)
    {
        var connectionString = await App.GetConnectionStringAsync("taskboard", Browser.Cancel);
        await using var database = new NpgsqlConnection(connectionString);
        await database.OpenAsync(Browser.Cancel);
        await using var command = new NpgsqlCommand(sql, database);
        return await command.ExecuteScalarAsync(Browser.Cancel);
    }

    /// <summary>
    /// A user of a test's own, with the seeded password, so that what it builds does not show on a seeded
    /// user's overview. Gives the email address.
    /// </summary>
    public async Task<string> NewUserAsync()
    {
        var email = $"{Guid.NewGuid():N}@example.test";
        await SqlAsync(
            $"""
            insert into "AspNetUsers"
            select made.* from "AspNetUsers" carol, jsonb_populate_record(carol, jsonb_build_object(
                'Id', gen_random_uuid(), 'UserName', '{email}', 'NormalizedUserName', upper('{email}'),
                'Email', '{email}', 'NormalizedEmail', upper('{email}'))) made
            where carol."Email" = 'carol@example.test'
            """);
        return email;
    }

    public Browser NewBrowser(string resource = Web) => new(App.GetEndpoint(resource, "http"));
}
