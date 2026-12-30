using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.Server.Tests;

/// <summary>A fresh board owned by Alice, so that no test sees the changes of another.</summary>
public sealed class TestBoard
{
    private TestBoard(HttpClient owner, Guid id)
    {
        Owner = owner;
        Id = id;
    }

    public HttpClient Owner { get; }
    public Guid Id { get; }
    public string Url => $"/api/boards/{Id}";

    public static async Task<TestBoard> Create(ServerFixture server, params string[] listNames)
    {
        var owner = await server.SignIn("alice");
        var created = await owner.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Test board"), Ct);
        var board = new TestBoard(owner, (await Body<BoardSummaryDto>(created)).Id);
        foreach (var name in listNames)
        {
            await board.AddList(name);
        }

        return board;
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static async Task<T> Body<T>(HttpResponseMessage response)
    {
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode} from {response.RequestMessage?.RequestUri}");
        return (await response.Content.ReadFromJsonAsync<T>(Ct))!;
    }

    public async Task<BoardDto> Read() => await Body<BoardDto>(await Owner.GetAsync(Url, Ct));

    public async Task<ListDto> AddList(string name) =>
        await Body<ListDto>(await Owner.PostAsJsonAsync($"{Url}/lists", new CreateListRequest(name), Ct));

    public async Task<Guid> ListId(string name) => (await Read()).Lists.Single(l => l.Name == name).Id;

    public async Task<Guid> AddCard(string list, string title)
    {
        var response = await Owner.PostAsJsonAsync($"{Url}/lists/{await ListId(list)}/cards", new CreateCardRequest(title), Ct);
        return (await Body<CardSummaryDto>(response)).Id;
    }

    public async Task<CardDetailDto> Card(Guid cardId) =>
        await Body<CardDetailDto>(await Owner.GetAsync($"{Url}/cards/{cardId}", Ct));

    public Task<HttpResponseMessage> Update(Guid cardId, UpdateCardRequest request, HttpClient? client = null) =>
        (client ?? Owner).PutAsJsonAsync($"{Url}/cards/{cardId}", request, Ct);

    public async Task<HttpResponseMessage> Move(Guid cardId, string list, Guid? onCardId) =>
        await Owner.PostAsJsonAsync($"{Url}/cards/{cardId}/move", new MoveCardRequest(await ListId(list), onCardId), Ct);

    public async Task<LabelDto> AddLabel(string name, LabelColor color = LabelColor.Blue) =>
        await Body<LabelDto>(await Owner.PostAsJsonAsync($"{Url}/labels", new CreateLabelRequest(name, color), Ct));

    public async Task<MemberDto> AddMember(string name) =>
        await Body<MemberDto>(await Owner.PostAsJsonAsync($"{Url}/members", new AddMemberRequest(ServerFixture.Email(name)), Ct));

    /// <summary>"Backlog: a, b | Done: c"</summary>
    public async Task<string> Layout() => string.Join(" | ", (await Read()).Lists.Select(l =>
        $"{l.Name}: {string.Join(", ", l.Cards.Select(c => c.Title))}".TrimEnd()));

    public static UpdateCardRequest Unchanged(CardDetailDto card) => new(
        card.Title, card.Description, card.DueDate, card.LabelIds, card.AssigneeIds, card.Checklist, null, card.Version);

    public static void AssertStatus(HttpStatusCode expected, HttpResponseMessage response) =>
        Assert.Equal(expected, response.StatusCode);
}
