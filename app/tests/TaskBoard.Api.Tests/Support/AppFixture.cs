using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TaskBoard.Api.Tests.Support;

/// <summary>
/// The application running in Development against its own freshly seeded database.
/// Use as <c>IClassFixture&lt;AppFixture&gt;</c>; test classes then run in parallel without sharing data.
/// </summary>
public sealed class AppFixture : IAsyncLifetime
{
    private string _connectionString = "";
    private WebApplicationFactory<Program> _factory = null!;

    public async Task InitializeAsync()
    {
        _connectionString = await PostgresServer.NewDatabaseAsync();
        _factory = Start();
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    /// <summary>Stops the application and starts it again on the same database.</summary>
    public async Task RestartAsync()
    {
        await _factory.DisposeAsync();
        _factory = Start();
    }

    /// <summary>A browser that is not signed in.</summary>
    public ApiSession NewSession(string baseAddress = "http://localhost") =>
        new(_factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri(baseAddress),
            AllowAutoRedirect = false,
        }));

    /// <summary>A browser signed in as one of the seeded users.</summary>
    public async Task<ApiSession> SignInAsync(string email)
    {
        var session = NewSession();
        (await session.SignInAsync(email)).EnsureSuccessStatusCode();
        return session;
    }

    private WebApplicationFactory<Program> Start() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:taskboard", _connectionString);
        });
}
