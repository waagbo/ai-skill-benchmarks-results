using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using TaskBoard.Contracts;
using TaskBoard.IntegrationTests;
using TaskBoard.Web.Data;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(PostgresServer))]

namespace TaskBoard.IntegrationTests;

/// <summary>One real PostgreSQL server for the test run; every app gets its own database.</summary>
public sealed class PostgresServer : IAsyncLifetime
{
    // Every test app keeps its own pool of idle connections, more together than the default limit of 100.
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18.6")
        .WithCommand("-c", "max_connections=500")
        .Build();

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public ValueTask DisposeAsync() => _container.DisposeAsync();

    // PostgreSQL refuses concurrent CREATE DATABASE from the same template.
    private readonly SemaphoreSlim _creating = new(1);

    public async Task<string> CreateDatabaseAsync()
    {
        var name = $"test_{Guid.NewGuid():N}";
        await using var connection = new NpgsqlConnection(_container.GetConnectionString());
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"CREATE DATABASE {name}", connection);
        await _creating.WaitAsync();
        try
        {
            await command.ExecuteNonQueryAsync();
        }
        finally
        {
            _creating.Release();
        }
        return new NpgsqlConnectionStringBuilder(_container.GetConnectionString()) { Database = name }.ConnectionString;
    }
}

public sealed class BoardApp(string connectionString, string environment = "Development") : WebApplicationFactory<Program>
{
    public string ConnectionString => connectionString;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);
        builder.UseSetting("ConnectionStrings:taskboard", connectionString);
    }
}

public static class Clients
{
    public const string Alice = "alice@example.test";
    public const string Bob = "bob@example.test";
    public const string Carol = "carol@example.test";
    public const string Dave = "dave@example.test";
    public const string Password = "Passw0rd!";

    public static HttpClient ApiClient(this BoardApp app, bool handleCookies = true)
    {
        var client = app.CreateClient(new() { HandleCookies = handleCookies, AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add(ApiHeaders.Csrf, "1");
        return client;
    }

    /// <summary>Sets a member's role directly, for tests about what the role allows.</summary>
    public static async Task SetRoleAsync(this BoardApp app, string email, BoardRole role)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BoardDbContext>();
        await db.BoardMembers.Where(m => m.User.Email == email)
            .ExecuteUpdateAsync(set => set.SetProperty(m => m.Role, role), TestContext.Current.CancellationToken);
    }

    public static async Task<HttpClient> SignedInAsync(this BoardApp app, string email)
    {
        var client = app.ApiClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password), TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return client;
    }
}

/// <summary>Reads the seeded board through the API.</summary>
public static class Boards
{
    public static async Task<BoardDetail> RelaunchAsync(this HttpClient client)
    {
        var ct = TestContext.Current.CancellationToken;
        var boards = await client.GetFromJsonAsync<BoardSummary[]>("/api/boards", ct);
        return await client.BoardAsync(boards!.Single(b => b.Name == "Website relaunch").Id);
    }

    public static async Task<BoardDetail> BoardAsync(this HttpClient client, Guid id) =>
        (await client.GetFromJsonAsync<BoardDetail>($"/api/boards/{id}", TestContext.Current.CancellationToken))!;

    public static ListDto List(this BoardDetail board, string name) => board.Lists.Single(l => l.Name == name);

    public static CardSummary Card(this BoardDetail board, string title) =>
        board.Lists.SelectMany(l => l.Cards).Single(c => c.Title == title);
}

/// <summary>Opens and saves cards the way the dialog does.</summary>
public static class Cards
{
    public static async Task<CardDetail> CardAsync(this HttpClient client, Guid id) =>
        (await client.GetFromJsonAsync<CardDetail>($"/api/cards/{id}", TestContext.Current.CancellationToken))!;

    /// <summary>A save that changes nothing; tests alter it with <c>with</c>.</summary>
    public static SaveCardRequest Unchanged(this CardDetail card) =>
        new(card.Version, card.Title, card.Description, card.ListId, card.DueDate, card.Checklist, card.LabelIds, card.AssigneeIds);

    public static Task<HttpResponseMessage> SaveAsync(this HttpClient client, Guid id, SaveCardRequest request) =>
        client.PutAsJsonAsync($"/api/cards/{id}", request, TestContext.Current.CancellationToken);
}
