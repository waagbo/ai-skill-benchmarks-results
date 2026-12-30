using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using TaskBoard.Shared;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(TaskBoard.Tests.Database))]

namespace TaskBoard.Tests;

/// <summary>One PostgreSQL container for the whole run. Tests keep apart by using their own boards.</summary>
public sealed class Database : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18.6").Build();

    public App App { get; private set; } = null!;

    public App Start() => new(_container.GetConnectionString());

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        App = Start();
        // Migrate and seed once, before tests run side by side.
        using var client = App.CreateClient();
    }

    public async ValueTask DisposeAsync()
    {
        await App.DisposeAsync();
        await _container.DisposeAsync();
    }
}

public sealed class App(string connectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:taskboarddb", connectionString);
    }

    public HttpClient CreateApiClient()
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(ApiHeaders.CsrfHeader, "1");
        return client;
    }

    public async Task<HttpClient> SignInAsync(string name)
    {
        var client = CreateApiClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest($"{name}@example.test", "Passw0rd!"));
        response.EnsureSuccessStatusCode();
        return client;
    }
}

/// <summary>Short forms for the requests the tests repeat.</summary>
public static class ApiExtensions
{
    private sealed record Created(Guid Id);

    public static async Task<Guid> CreateAsync<T>(this HttpClient client, string url, T body)
    {
        var response = await client.PostAsJsonAsync(url, body);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Created>())!.Id;
    }

    public static Task<Guid> CreateBoardAsync(this HttpClient client, string name = "Test board") =>
        client.CreateAsync("/api/boards", new CreateBoardRequest(name));

    public static Task<Guid> CreateListAsync(this HttpClient client, Guid boardId, string name) =>
        client.CreateAsync($"/api/boards/{boardId}/lists", new CreateListRequest(name));

    public static Task<Guid> CreateCardAsync(this HttpClient client, Guid listId, string title) =>
        client.CreateAsync($"/api/lists/{listId}/cards", new CreateCardRequest(title));

    public static async Task<BoardDto> GetBoardAsync(this HttpClient client, Guid boardId) =>
        (await client.GetFromJsonAsync<BoardDto>($"/api/boards/{boardId}"))!;

    public static async Task<CardDto> GetCardAsync(this HttpClient client, Guid cardId) =>
        (await client.GetFromJsonAsync<CardDto>($"/api/cards/{cardId}"))!;

    public static UpdateCardRequest ToUpdate(this CardDto card) =>
        new(card.Title, card.Description, card.DueDate, null, card.LabelIds, card.AssigneeIds, card.Checklist, card.Version);

    /// <summary>The board as "A B | C" — card titles per list, in order.</summary>
    public static async Task<string> LayoutAsync(this HttpClient client, Guid boardId) =>
        string.Join(" | ", (await client.GetBoardAsync(boardId)).Lists.Select(l => string.Join(' ', l.Cards.Select(c => c.Title))));
}
