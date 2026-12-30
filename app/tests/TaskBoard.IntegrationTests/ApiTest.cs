using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using Xunit;

namespace TaskBoard.IntegrationTests;

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "postgres";
}

/// <summary>Every test gets an application with a freshly seeded database.</summary>
[Collection(PostgresCollection.Name)]
public abstract class ApiTest(PostgresFixture postgres) : IAsyncLifetime
{
    protected const string Alice = "alice@example.test";
    protected const string Bob = "bob@example.test";
    protected const string Carol = "carol@example.test";

    protected TaskBoardApp App { get; private set; } = default!;

    public Task InitializeAsync()
    {
        App = new TaskBoardApp(postgres.NewConnectionString());
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await App.DisposeAsync();

    protected static HttpClient Anonymous(TaskBoardApp app)
    {
        var client = app.CreateClient();
        client.DefaultRequestHeaders.Add(ApiHeaders.Csrf, "1");
        return client;
    }

    protected async Task<HttpClient> SignInAsync(string email, TaskBoardApp? app = null)
    {
        var client = Anonymous(app ?? App);
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, SeedData.Password));
        response.EnsureSuccessStatusCode();
        return client;
    }

    /// <summary>Alice, her seeded board and the address of that board.</summary>
    protected async Task<(HttpClient Alice, BoardDto Board, string Url)> ArrangeAsync()
    {
        var alice = await SignInAsync(Alice);
        var board = await SeededBoardAsync(alice);
        return (alice, board, $"/api/boards/{board.Id}");
    }

    /// <summary>What is really in the database, past the API and its filters.</summary>
    protected async Task<T> InDatabaseAsync<T>(Func<AppDbContext, Task<T>> read)
    {
        await using var scope = App.Services.CreateAsyncScope();
        return await read(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    protected static async Task<BoardDto> SeededBoardAsync(HttpClient client)
    {
        var boards = await client.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards");
        return await GetBoardAsync(client, boards!.Single(b => b.Name == "Website relaunch").Id);
    }

    protected static async Task<BoardDto> GetBoardAsync(HttpClient client, Guid boardId) =>
        (await client.GetFromJsonAsync<BoardDto>($"/api/boards/{boardId}"))!;

    protected static async Task<BoardDto> ReadBoardAsync(HttpResponseMessage response)
    {
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<BoardDto>())!;
    }

    protected static CardDto Card(BoardDto board, string title) =>
        board.Lists.SelectMany(l => l.Cards).Single(c => c.Title == title);

    protected static ListDto List(BoardDto board, string name) => board.Lists.Single(l => l.Name == name);

    protected static Guid ListOf(BoardDto board, CardDto card) => board.Lists.Single(l => l.Cards.Any(c => c.Id == card.Id)).Id;

    protected static MoveCardRequest Move(CardDto card, Guid listId, Guid? beforeCardId = null) =>
        new(listId, beforeCardId, card.MoveCount);

    protected static ArchiveCardRequest Seen(CardDto card) => new(card.Version, card.MoveCount);

    protected static string[] Titles(BoardDto board, string list) => [.. List(board, list).Cards.Select(c => c.Title)];

    /// <summary>An update that changes nothing; tests override what they are about.</summary>
    protected static UpdateCardRequest Unchanged(BoardDto board, CardDto card) => new(
        card.Title, card.Description, card.DueDate, card.LabelIds, card.AssigneeIds, card.Checklist,
        null, card.Version, card.MoveCount);
}
