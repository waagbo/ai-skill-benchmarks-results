using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Npgsql;
using TaskBoard.Shared;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(TaskBoard.Tests.PostgresServer))]

namespace TaskBoard.Tests;

/// <summary>One real PostgreSQL server for the whole run. Each test gets its own database on it.</summary>
public sealed class PostgresServer : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18.6").Build();

    public string NewDatabase() => new NpgsqlConnectionStringBuilder(_container.GetConnectionString())
    {
        Database = "test_" + Guid.NewGuid().ToString("N"),
        Pooling = false,
    }.ConnectionString;

    public async ValueTask InitializeAsync() => await _container.StartAsync();
    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}

public sealed class TestApp(string connectionString) : WebApplicationFactory<Program>
{
    public const string Password = "Passw0rd!";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:taskboard", connectionString);
    }

    public HttpClient Anonymous()
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(ApiHeaders.Client, "1");
        return client;
    }

    public async Task<HttpClient> SignedIn(string who)
    {
        var client = Anonymous();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest($"{who}@example.test", Password));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return client;
    }
}

public static class ApiExtensions
{
    public static async Task<BoardDto> SeededBoard(this HttpClient client)
    {
        var summary = Assert.Single((await client.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards"))!);
        return await client.Board(summary.Id);
    }

    public static async Task<BoardDto> Board(this HttpClient client, Guid id) =>
        (await client.GetFromJsonAsync<BoardDto>($"/api/boards/{id}"))!;

    public static ListDto List(this BoardDto board, string name) => board.Lists.Single(l => l.Name == name);

    public static CardDto Card(this BoardDto board, string title) =>
        board.Lists.SelectMany(l => l.Cards).Single(c => c.Title == title);

    public static string[] Titles(this BoardDto board, string list) => [.. board.List(list).Cards.Select(c => c.Title)];

    public static UpdateCardRequest Edit(this CardDto card, Guid listId) =>
        new(card.Title, card.Description, card.DueDate, listId, card.LabelIds, card.AssigneeIds, card.Checklist, card.Version);
}
