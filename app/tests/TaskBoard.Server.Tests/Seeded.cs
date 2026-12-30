using System.Net;
using TaskBoard.Shared;

namespace TaskBoard.Server.Tests;

/// <summary>A running application with Alice signed in on the seeded board.</summary>
public sealed class Seeded : IAsyncDisposable
{
    private Seeded(TestApp app, Browser alice, Guid boardId)
    {
        App = app;
        Alice = alice;
        BoardId = boardId;
    }

    public TestApp App { get; }
    public Browser Alice { get; }
    public Guid BoardId { get; }
    public string Url => $"/api/boards/{BoardId}";

    public static async Task<Seeded> Start(Postgres postgres)
    {
        var app = new TestApp(postgres.NewDatabase());
        var alice = await app.SignedIn();
        var boards = await alice.Get("/api/boards").Read<List<BoardSummaryDto>>();
        return new Seeded(app, alice, boards.Single().Id);
    }

    public Task<BoardDto> Board() => Alice.Get(Url).Read<BoardDto>();

    public async Task<ListDto> List(string name) => (await Board()).Lists.Single(l => l.Name == name);

    public async Task<CardSummaryDto> Card(string title) =>
        (await Board()).Lists.SelectMany(l => l.Cards).Single(c => c.Title == title);

    public async Task<CardDto> Open(string title) =>
        await Alice.Get($"{Url}/cards/{(await Card(title)).Id}").Read<CardDto>();

    public async Task<Guid> Label(string name) => (await Board()).Labels.Single(l => l.Name == name).Id;

    public async Task<Guid> Member(string name) => (await Board()).Members.Single(m => m.Name == name).Id;

    public async Task<string> Titles(string list) => string.Join(", ", (await List(list)).Cards.Select(c => c.Title));

    public async Task<string> ListNames() => string.Join(", ", (await Board()).Lists.Select(l => l.Name));

    public ValueTask DisposeAsync() => App.DisposeAsync();
}
