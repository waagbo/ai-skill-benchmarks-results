using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

/// <summary>A seeded application per test, with Alice (owner) and Bob (member) signed in.</summary>
public abstract class ApiTest(PostgresFixture postgres) : IAsyncLifetime
{
    protected static CancellationToken Cancel => TestContext.Current.CancellationToken;

    protected string Database { get; } = postgres.NewDatabase();
    protected App App { get; private set; } = null!;
    protected HttpClient Alice { get; private set; } = null!;
    protected HttpClient Bob { get; private set; } = null!;

    /// <summary>The seeded board, as it was when the test started.</summary>
    protected BoardDto Seeded { get; private set; } = null!;

    protected string BoardUrl => $"/api/boards/{Seeded.Id}";

    public async ValueTask InitializeAsync()
    {
        App = new App(Database);
        Alice = await App.SignedInAs(App.Alice);
        Bob = await App.SignedInAs(App.Bob);
        var boards = await Alice.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards");
        Seeded = await Load(boards!.Single().Id);
    }

    public async ValueTask DisposeAsync() => await App.DisposeAsync();

    protected async Task<BoardDto> Load(Guid boardId) =>
        (await Alice.GetFromJsonAsync<BoardDto>($"/api/boards/{boardId}", Cancel))!;

    protected Task<BoardDto> Reload() => Load(Seeded.Id);

    protected ListDto List(string name) => Seeded.Lists.Single(l => l.Name == name);

    protected CardSummaryDto CardNamed(string title) => Seeded.Lists.SelectMany(l => l.Cards).Single(c => c.Title == title);

    protected async Task<CardDto> Open(string title) =>
        (await Alice.GetFromJsonAsync<CardDto>($"{BoardUrl}/cards/{CardNamed(title).Id}", Cancel))!;

    protected static string[] Titles(BoardDto board, string list) =>
        board.Lists.Single(l => l.Name == list).Cards.Select(c => c.Title).ToArray();

    /// <summary>The update the dialog sends when the user presses Save without changing anything.</summary>
    protected static UpdateCardRequest Unchanged(CardDto card) => new(
        card.Title, card.Description, card.DueDate, null, card.LabelIds, card.AssigneeIds, card.Checklist, card.Version);

    protected static async Task Expect(HttpStatusCode expected, Task<HttpResponseMessage> request)
    {
        using var response = await request;
        var body = await response.Content.ReadAsStringAsync(Cancel);
        Assert.True(expected == response.StatusCode, $"Expected {expected}, got {response.StatusCode}: {body}");
    }
}
