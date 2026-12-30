using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

/// <summary>Short names for the calls that the client makes.</summary>
public static class Api
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    public static async Task<Guid> CreateBoardAsync(this HttpClient user, string name = "Website relaunch")
    {
        var id = Guid.NewGuid();
        await (await user.PostAsJsonAsync("/api/boards", new CreateBoardRequest(id, name), Cancel)).AssertDoneAsync();
        return id;
    }

    public static async Task<OverviewDto> OverviewAsync(this HttpClient user) =>
        (await user.GetFromJsonAsync<OverviewDto>("/api/boards", Cancel))!;

    public static async Task<BoardDto> BoardAsync(this HttpClient user, Guid board) =>
        (await user.GetFromJsonAsync<BoardDto>($"/api/boards/{board}", Cancel))!;

    public static Task<HttpResponseMessage> AddMemberAsync(this HttpClient user, Guid board, string email) =>
        user.PostAsJsonAsync($"/api/boards/{board}/members", new AddMemberRequest(email), Cancel);

    public static Task<HttpResponseMessage> PostAsync(this HttpClient user, string url, object? body = null) =>
        user.PostAsJsonAsync(url, body ?? new { }, Cancel);

    public static Task<HttpResponseMessage> PutAsync(this HttpClient user, string url, object body) =>
        user.PutAsJsonAsync(url, body, Cancel);

    public static Task<HttpResponseMessage> RemoveAsync(this HttpClient user, string url) => user.DeleteAsync(url, Cancel);

    public static async Task AssertDoneAsync(this HttpResponseMessage response) =>
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {await response.Content.ReadAsStringAsync(Cancel)}");

    public static async Task AssertRefusedAsync(this HttpResponseMessage response, HttpStatusCode status, string code)
    {
        var body = await response.Content.ReadAsStringAsync(Cancel);
        Assert.True(response.StatusCode == status, $"Expected {status} {code}, got {response.StatusCode}: {body}");
        var error = System.Text.Json.JsonSerializer.Deserialize<ErrorDto>(body, System.Text.Json.JsonSerializerOptions.Web);
        Assert.Equal(code, error!.Code);
    }
}

/// <summary>Alice owns a board, Bob is a member of it, Carol is not.</summary>
public sealed class Team(TestApp app, HttpClient alice, HttpClient bob, HttpClient carol, Guid board, Dictionary<string, Guid> ids) : IAsyncDisposable
{
    public TestApp App => app;

    public HttpClient Alice => alice;

    public HttpClient Bob => bob;

    public HttpClient Carol => carol;

    public Guid Board => board;

    public Guid AliceId => ids["alice"];

    public Guid BobId => ids["bob"];

    public Guid CarolId => ids["carol"];

    public string Url => $"/api/boards/{board}";

    public static async Task<Team> CreateAsync(PostgresServer postgres)
    {
        var app = new TestApp(postgres);
        var ids = new Dictionary<string, Guid>
        {
            ["alice"] = (await app.CreateUserAsync("alice@example.test", "Alice Berg")).Id,
            ["bob"] = (await app.CreateUserAsync("bob@example.test", "Bob Lind")).Id,
            ["carol"] = (await app.CreateUserAsync("carol@example.test", "Carol Dahl")).Id,
        };
        var alice = await app.SignedInAsync("alice@example.test");
        var bob = await app.SignedInAsync("bob@example.test");
        var carol = await app.SignedInAsync("carol@example.test");
        var board = await alice.CreateBoardAsync();
        await (await alice.AddMemberAsync(board, "bob@example.test")).AssertDoneAsync();
        return new Team(app, alice, bob, carol, board, ids);
    }

    public ValueTask DisposeAsync() => app.DisposeAsync();
}

public static class ListApi
{
    public static async Task<Guid> CreateListAsync(this Team team, string name)
    {
        var id = Guid.NewGuid();
        await (await team.Alice.PostAsync($"{team.Url}/lists", new CreateListRequest(id, name))).AssertDoneAsync();
        return id;
    }

    public static async Task<Guid> CreateCardAsync(this Team team, Guid list, string title)
    {
        var id = Guid.NewGuid();
        await (await team.Alice.PostAsync($"{team.Url}/lists/{list}/cards", new CreateCardRequest(id, title))).AssertDoneAsync();
        return id;
    }

    public static async Task<List<ListDto>> ListsAsync(this Team team) => (await team.Alice.BoardAsync(team.Board)).Lists;

    public static async Task<CardDto> CardAsync(this Team team, Guid card) =>
        (await team.ListsAsync()).SelectMany(l => l.Cards).Single(c => c.Id == card);

    /// <summary>"Backlog: A, B | Done:" says what the board shows.</summary>
    public static async Task<string> PictureAsync(this Team team) =>
        string.Join(" | ", (await team.ListsAsync()).Select(l => $"{l.Name}: {string.Join(", ", l.Cards.Select(c => c.Title))}".TrimEnd()));
}

public static class CardApi
{
    /// <summary>The request that the dialog sends when nothing but <paramref name="change"/> was edited.</summary>
    public static async Task<UpdateCardRequest> EditAsync(this Team team, Guid card, Func<UpdateCardRequest, UpdateCardRequest>? change = null)
    {
        var (list, found) = (await team.ListsAsync()).SelectMany(l => l.Cards.Select(c => (l.Id, c))).Single(x => x.c.Id == card);
        var request = new UpdateCardRequest(Guid.NewGuid(), found.Version, found.Title, found.Description, list, found.DueDate, found.LabelIds, found.AssigneeIds, found.Checklist);
        return change?.Invoke(request) ?? request;
    }

    public static Task<HttpResponseMessage> SaveAsync(this Team team, Guid card, UpdateCardRequest request, HttpClient? user = null) =>
        (user ?? team.Alice).PutAsync($"{team.Url}/cards/{card}", request);
}
