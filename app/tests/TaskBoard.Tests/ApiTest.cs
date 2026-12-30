using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;
using TaskBoard.TestSupport;

namespace TaskBoard.Tests;

/// <summary>A fresh seeded server per test, and helpers that call it the way the client does.</summary>
public abstract class ApiTest(Postgres postgres) : IAsyncLifetime
{
    protected TestApp App { get; } = new(postgres);
    protected Postgres Postgres => postgres;

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public async ValueTask DisposeAsync() => await App.DisposeAsync();

    protected HttpClient Anonymous()
    {
        var client = App.CreateClient();
        client.DefaultRequestHeaders.Add(Api.RequestHeader, "1");
        return client;
    }

    protected async Task<HttpClient> SignInAsync(string name)
    {
        var client = Anonymous();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest($"{name}@example.test", "Passw0rd!"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return client;
    }

    protected static async Task<BoardDto> BoardAsync(HttpClient client)
    {
        var boards = await client.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards");
        return (await client.GetFromJsonAsync<BoardDto>($"/api/boards/{boards![0].Id}"))!;
    }

    protected static ListDto List(BoardDto board, string name) => board.Lists.Single(l => l.Name == name);

    protected static CardDto Card(BoardDto board, string title) =>
        board.Lists.SelectMany(l => l.Cards).Single(c => c.Title == title);

    protected static string[] Titles(BoardDto board, string list) => [.. List(board, list).Cards.Select(c => c.Title)];

    protected static SaveCardRequest Unchanged(BoardDto board, CardDto card) => new(
        card.Version, card.Title, card.Description,
        board.Lists.Single(l => l.Cards.Any(c => c.Id == card.Id)).Id,
        null, card.DueDate, card.LabelIds, card.AssigneeIds, card.Checklist);

    protected static async Task AssertStatusAsync(HttpStatusCode expected, Task<HttpResponseMessage> call)
    {
        var response = await call;
        Assert.True(expected == response.StatusCode,
            $"Expected {expected}, got {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
    }
}
