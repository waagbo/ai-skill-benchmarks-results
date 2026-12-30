using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

/// <summary>
/// A board of the test's own, with its owner signed in. Everything goes through the API.
/// </summary>
public sealed class TestBoard : IDisposable
{
    private TestBoard(Browser owner, Guid id)
    {
        Owner = owner;
        Id = id;
    }

    public Browser Owner { get; }
    public Guid Id { get; }
    public string Url => $"api/boards/{Id}";

    public static async Task<TestBoard> CreateAsync(WebServer server, params string[] lists)
    {
        var owner = await server.SignedInAsync(await server.NewUserAsync("Olga Owner"));
        var response = await owner.SendAsync(HttpMethod.Post, "api/boards", new CreateBoardRequest("Test board"));
        var board = new TestBoard(owner, await response.IdAsync());
        foreach (var list in lists)
        {
            await board.AddListAsync(list);
        }

        return board;
    }

    public Task<BoardDto> ReadAsync() => Owner.GetAsync<BoardDto>(Url);

    public async Task<ListDto> ListAsync(string name) => (await ReadAsync()).Lists.Single(l => l.Name == name);

    public async Task<CardDto> CardAsync(string title) =>
        (await ReadAsync()).Lists.SelectMany(l => l.Cards).Single(c => c.Title == title);

    /// <summary>The titles of the cards of one list, in their order.</summary>
    public async Task<IReadOnlyList<string>> TitlesAsync(string list) =>
        [.. (await ListAsync(list)).Cards.Select(c => c.Title)];

    public async Task<Guid> AddListAsync(string name) =>
        await (await Owner.SendAsync(HttpMethod.Post, $"{Url}/lists", new ListNameRequest(name))).IdAsync();

    public async Task<Guid> AddCardAsync(string list, string title)
    {
        var listId = (await ListAsync(list)).Id;
        var response = await Owner.SendAsync(
            HttpMethod.Post, $"{Url}/lists/{listId}/cards", new CreateCardRequest(title));
        return await response.IdAsync();
    }

    public void Dispose() => Owner.Dispose();
}

public static class Answers
{
    public static async Task<Guid> IdAsync(this HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CreatedDto>(TestContext.Current.CancellationToken))!.Id;
    }

    /// <summary>The status and the code of a refusal.</summary>
    public static async Task<(HttpStatusCode Status, string? Code)> RefusalAsync(this HttpResponseMessage response)
    {
        Assert.False(response.IsSuccessStatusCode, "The request was not refused.");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return (response.StatusCode, body.TryGetProperty("code", out var code) ? code.GetString() : null);
    }
}

public static class CardRequests
{
    public static Task<CardDetailDto> OpenAsync(this TestBoard board, Guid card) =>
        board.Owner.GetAsync<CardDetailDto>($"{board.Url}/cards/{card}");

    /// <summary>A save of the card as it was opened, to be changed with <c>with</c>.</summary>
    public static SaveCardRequest Unchanged(this CardDetailDto card) => new(
        card.Title, card.Description, card.Due, card.ListId,
        card.LabelIds, card.AssigneeIds, card.Checklist, card.Version);

    public static Task<HttpResponseMessage> SaveAsync(this TestBoard board, Guid card, SaveCardRequest save) =>
        board.Owner.SendAsync(HttpMethod.Put, $"{board.Url}/cards/{card}", save);

    public static async Task<HttpResponseMessage> DragAsync(
        this TestBoard board, string title, string toList, string? over = null, int? placement = null)
    {
        var card = await board.CardAsync(title);
        var target = await board.ListAsync(toList);
        return await board.Owner.SendAsync(
            HttpMethod.Post,
            $"{board.Url}/cards/{card.Id}/move",
            new MoveCardRequest(
                target.Id, over is null ? null : (await board.CardAsync(over)).Id, placement ?? card.Placement));
    }

    public static Task<HttpResponseMessage> ArchiveAsync(this TestBoard board, Guid card) =>
        board.Owner.SendAsync(HttpMethod.Post, $"{board.Url}/cards/{card}/archive");

    public static Task<HttpResponseMessage> RestoreAsync(this TestBoard board, Guid card) =>
        board.Owner.SendAsync(HttpMethod.Post, $"{board.Url}/cards/{card}/restore");
}

public sealed record TestMember(Browser Browser, Guid Id, string Email) : IDisposable
{
    public void Dispose() => Browser.Dispose();
}

public static class Members
{
    /// <summary>A new user, signed in, whom the owner has put on the board.</summary>
    public static async Task<TestMember> AddMemberAsync(
        this TestBoard board, WebServer server, string name, BoardRole role = BoardRole.Editor)
    {
        var email = await server.NewUserAsync(name);
        var browser = await server.SignedInAsync(email);
        var response = await board.Owner.SendAsync(
            HttpMethod.Post, $"{board.Url}/members", new AddMemberRequest(email, role));
        response.EnsureSuccessStatusCode();
        return new(browser, (await browser.GetAsync<UserDto>("api/auth/me")).Id, email);
    }
}
