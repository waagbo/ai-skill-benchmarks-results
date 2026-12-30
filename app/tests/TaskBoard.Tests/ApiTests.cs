using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;

namespace TaskBoard.Tests;

/// <summary>Each test makes its own board, so that they do not depend on each other.</summary>
public class ApiTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static async Task<BoardDto> GetBoardAsync(HttpClient client, Guid id) =>
        (await client.GetFromJsonAsync<BoardDto>($"api/boards/{id}", Ct))!;

    private static async Task<BoardDto> NewBoardAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("api/boards", new NameRequest("Test board"), Ct);
        var id = (await response.Content.ReadFromJsonAsync<BoardSummaryDto>(Ct))!.Id;
        foreach (var list in (string[])["First", "Second"])
        {
            (await client.PostAsJsonAsync($"api/boards/{id}/lists", new NameRequest(list), Ct)).EnsureSuccessStatusCode();
        }

        var board = await GetBoardAsync(client, id);
        foreach (var title in (string[])["a", "b", "c"])
        {
            (await client.PostAsJsonAsync($"api/lists/{board.Lists[0].Id}/cards", new CreateCardRequest(title), Ct)).EnsureSuccessStatusCode();
        }

        return await GetBoardAsync(client, id);
    }

    private static UpdateCardRequest Edit(CardDto card) => new(
        card.Title, card.Description, card.DueDate, null, card.LabelIds, card.AssigneeIds, card.Checklist, card.Version);

    private static string Titles(ListDto list) => string.Join("", list.Cards.Select(c => c.Title));

    [Fact]
    public async Task Seed_has_the_described_board()
    {
        var alice = await app.SignInAsync("alice");
        var summary = (await alice.GetFromJsonAsync<List<BoardSummaryDto>>("api/boards", Ct))!.Single(b => b.Name == "Website relaunch");
        var board = await GetBoardAsync(alice, summary.Id);

        Assert.True(board.IsOwner);
        Assert.Equal(["Alice Berg", "Bob Lind"], board.Members.Select(m => m.Name));
        Assert.Equal(["Backlog", "In progress", "Review", "Done"], board.Lists.Select(l => l.Name));
        Assert.Equal([3, 2, 2, 1], board.Lists.Select(l => l.Cards.Count));
    }

    [Fact]
    public async Task Nothing_but_sign_in_is_available_anonymously()
    {
        var client = app.CreateApiClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("api/boards", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"api/cards/{Guid.NewGuid()}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync("api/boards", new NameRequest("x"), Ct)).StatusCode);
    }

    [Fact]
    public async Task Changes_need_the_csrf_header()
    {
        var alice = await app.SignInAsync("alice");
        alice.DefaultRequestHeaders.Remove(Api.CsrfHeader);

        var response = await alice.PostAsJsonAsync("api/boards", new NameRequest("x"), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task People_who_are_not_members_cannot_see_or_change_a_board()
    {
        var alice = await app.SignInAsync("alice");
        var board = await NewBoardAsync(alice);
        var (list, card) = (board.Lists[0], board.Lists[0].Cards[0]);
        var carol = await app.SignInAsync("carol");

        HttpResponseMessage[] responses =
        [
            await carol.GetAsync($"api/boards/{board.Id}", Ct),
            await carol.GetAsync($"api/cards/{card.Id}", Ct),
            await carol.PutAsJsonAsync($"api/cards/{card.Id}", Edit(card), Ct),
            await carol.DeleteAsync($"api/cards/{card.Id}", Ct),
            await carol.PostAsJsonAsync($"api/cards/{card.Id}/move", new MoveCardRequest(list.Id, null), Ct),
            await carol.PostAsJsonAsync($"api/lists/{list.Id}/cards", new CreateCardRequest("x"), Ct),
            await carol.PutAsJsonAsync($"api/lists/{list.Id}", new NameRequest("x"), Ct),
            await carol.PostAsJsonAsync($"api/lists/{list.Id}/move", new MoveListRequest(1), Ct),
            await carol.PostAsJsonAsync($"api/boards/{board.Id}/lists", new NameRequest("x"), Ct),
            await carol.PostAsJsonAsync($"api/boards/{board.Id}/members", new AddMemberRequest("carol@example.test"), Ct),
        ];

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
    }

    [Fact]
    public async Task Only_the_owner_manages_members_and_removal_unassigns()
    {
        var alice = await app.SignInAsync("alice");
        var board = await NewBoardAsync(alice);
        var card = board.Lists[0].Cards[0];
        (await alice.PostAsJsonAsync($"api/boards/{board.Id}/members", new AddMemberRequest("bob@example.test"), Ct)).EnsureSuccessStatusCode();
        var bobId = (await GetBoardAsync(alice, board.Id)).Members.Single(m => m.Name == "Bob Lind").Id;
        (await alice.PutAsJsonAsync($"api/cards/{card.Id}", Edit(card) with { AssigneeIds = [bobId] }, Ct)).EnsureSuccessStatusCode();

        var bob = await app.SignInAsync("bob");
        var byBob = await bob.PostAsJsonAsync($"api/boards/{board.Id}/members", new AddMemberRequest("carol@example.test"), Ct);
        Assert.Equal(HttpStatusCode.Forbidden, byBob.StatusCode);

        (await alice.DeleteAsync($"api/boards/{board.Id}/members/{bobId}", Ct)).EnsureSuccessStatusCode();
        Assert.Empty((await GetBoardAsync(alice, board.Id)).Lists[0].Cards[0].AssigneeIds);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync($"api/boards/{board.Id}", Ct)).StatusCode);
    }

    [Fact]
    public async Task Cards_keep_the_order_they_are_moved_into()
    {
        var alice = await app.SignInAsync("alice");
        var board = await NewBoardAsync(alice);
        var (first, second) = (board.Lists[0], board.Lists[1]);
        var (a, b, c) = (first.Cards[0], first.Cards[1], first.Cards[2]);

        async Task Move(CardDto card, ListDto to, CardDto? before) =>
            (await alice.PostAsJsonAsync($"api/cards/{card.Id}/move", new MoveCardRequest(to.Id, before?.Id), Ct)).EnsureSuccessStatusCode();

        await Move(c, first, a);
        Assert.Equal("cab", Titles((await GetBoardAsync(alice, board.Id)).Lists[0]));

        await Move(a, second, null);
        await Move(b, second, a);
        var moved = await GetBoardAsync(alice, board.Id);
        Assert.Equal(("c", "ba"), (Titles(moved.Lists[0]), Titles(moved.Lists[1])));
    }

    [Fact]
    public async Task Edits_are_stored_and_a_stale_edit_is_refused()
    {
        var alice = await app.SignInAsync("alice");
        var board = await NewBoardAsync(alice);
        var card = board.Lists[0].Cards[0];
        var edit = Edit(card) with
        {
            Description = "Text",
            DueDate = new DateOnly(2030, 1, 2),
            LabelIds = [board.Labels[0].Id],
            Checklist = [new("one", true), new("two", false)],
        };

        (await alice.PutAsJsonAsync($"api/cards/{card.Id}", edit, Ct)).EnsureSuccessStatusCode();
        var stored = (await alice.GetFromJsonAsync<CardDto>($"api/cards/{card.Id}", Ct))!;
        Assert.Equal(edit.Checklist, stored.Checklist);
        Assert.Equal(edit.LabelIds, stored.LabelIds);

        var stale = await alice.PutAsJsonAsync($"api/cards/{card.Id}", edit with { Title = "late" }, Ct);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);

        // Saving again with the same labels replaces them without clashing.
        (await alice.PutAsJsonAsync($"api/cards/{card.Id}", Edit(stored), Ct)).EnsureSuccessStatusCode();
    }
}
