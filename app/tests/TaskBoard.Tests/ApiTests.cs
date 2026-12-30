using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;

namespace TaskBoard.Tests;

public class ApiTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task Nothing_but_sign_in_is_available_anonymously()
    {
        var client = app.Anonymous();
        foreach (var url in new[] { "api/auth/me", "api/boards", $"api/boards/{Guid.NewGuid()}", "api/unknown" })
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(url)).StatusCode);
        var wrong = await client.PostAsJsonAsync("api/auth/login", new LoginRequest("alice@example.test", "wrong"));
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
    }

    [Fact]
    public async Task Responses_cannot_be_framed_and_unknown_hosts_are_refused()
    {
        var client = app.Anonymous();
        var page = await client.GetAsync("/");
        Assert.Contains("frame-ancestors 'none'", page.Headers.GetValues("Content-Security-Policy"));

        using var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Host = "attacker.example";
        Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task Changes_require_the_request_header()
    {
        var response = await app.Anonymous(csrfHeader: false)
            .PostAsJsonAsync("api/auth/login", new LoginRequest("alice@example.test", "Passw0rd!"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Seed_data_matches_the_specification()
    {
        var alice = await app.SignInAsync("alice");
        var summary = (await Boards(alice)).Single(b => b.Name == "Website relaunch");
        Assert.True(summary.IsOwner);
        var board = await Board(alice, summary.Id);
        Assert.Equal(["Backlog", "In progress", "Review", "Done"], board.Lists.Select(l => l.Name));
        Assert.Equal([3, 2, 2, 1], board.Lists.Select(l => l.Cards.Count));

        var blog = board.Lists[1].Cards[1];
        Assert.Equal("Move the blog to the new CMS", blog.Title);
        Assert.Equal(DateOnly.FromDateTime(DateTime.Now).AddDays(-1), blog.DueDate);
        Assert.Equal((6, 9), (blog.Checklist.Count(i => i.Done), blog.Checklist.Count));
        Assert.Equal(2, blog.AssigneeIds.Count);

        Assert.Contains(await Boards(await app.SignInAsync("bob")), b => b.Id == summary.Id && !b.IsOwner);
        Assert.DoesNotContain(await Boards(await app.SignInAsync("carol")), b => b.Id == summary.Id);
    }

    [Fact]
    public async Task Non_members_can_neither_see_nor_change_a_board()
    {
        var alice = await app.SignInAsync("alice");
        var board = await NewBoard(alice, "Private", "One");
        var list = board.Lists[0];
        var card = await NewCard(alice, board, list, "Secret");
        var carol = await app.SignInAsync("carol");
        var url = $"api/boards/{board.Id}";

        HttpResponseMessage[] responses =
        [
            await carol.GetAsync(url),
            await carol.PostAsJsonAsync($"{url}/lists", new NameRequest("x")),
            await carol.PutAsJsonAsync($"{url}/lists/{list.Id}", new NameRequest("x")),
            await carol.PostAsJsonAsync($"{url}/lists/{list.Id}/move", new MoveListRequest(0)),
            await carol.PostAsJsonAsync($"{url}/lists/{list.Id}/cards", new CreateCardRequest("x")),
            await carol.PostAsJsonAsync($"{url}/cards/{card.Id}/move", new MoveCardRequest(list.Id, null)),
            await carol.PutAsJsonAsync($"{url}/cards/{card.Id}", Edit(card)),
            await carol.PostAsync($"{url}/cards/{card.Id}/archive", null),
            await carol.PostAsync($"{url}/cards/{card.Id}/restore", null),
            await carol.GetAsync($"{url}/archive"),
            await carol.PostAsJsonAsync($"{url}/members", new AddMemberRequest("carol@example.test")),
        ];

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
    }

    [Fact]
    public async Task A_card_cannot_be_reached_or_moved_through_another_board()
    {
        var alice = await app.SignInAsync("alice");
        var theirs = await NewBoard(alice, "Theirs", "One");
        var secret = await NewCard(alice, theirs, theirs.Lists[0], "Secret");
        var carol = await app.SignInAsync("carol");
        var own = await NewBoard(carol, "Own", "Mine");

        var move = await carol.PostAsJsonAsync($"api/boards/{own.Id}/cards/{secret.Id}/move", new MoveCardRequest(own.Lists[0].Id, null));
        var save = await carol.PutAsJsonAsync($"api/boards/{own.Id}/cards/{secret.Id}", Edit(secret));
        var mine = await NewCard(carol, own, own.Lists[0], "Mine");
        var push = await carol.PostAsJsonAsync($"api/boards/{own.Id}/cards/{mine.Id}/move", new MoveCardRequest(theirs.Lists[0].Id, null));

        Assert.All([move, save, push], r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
    }

    [Fact]
    public async Task Cards_keep_their_order_when_moved()
    {
        var alice = await app.SignInAsync("alice");
        var board = await NewBoard(alice, "Order", "One", "Two");
        var (one, two) = (board.Lists[0].Id, board.Lists[1].Id);
        foreach (var title in new[] { "A", "B", "C" })
            await NewCard(alice, board, board.Lists[0], title);
        var cards = (await Board(alice, board.Id)).Lists[0].Cards;
        var (a, b, c) = (cards[0].Id, cards[1].Id, cards[2].Id);

        async Task Move(Guid card, Guid list, Guid? before) =>
            (await alice.PostAsJsonAsync($"api/boards/{board.Id}/cards/{card}/move", new MoveCardRequest(list, before))).EnsureSuccessStatusCode();
        async Task<string> Order(int list) =>
            string.Concat((await Board(alice, board.Id)).Lists[list].Cards.Select(x => x.Title));

        await Move(c, one, a);
        Assert.Equal("CAB", await Order(0));
        await Move(c, one, null);
        Assert.Equal("ABC", await Order(0));
        await Move(b, two, null);
        await Move(a, two, b);
        Assert.Equal(("C", "AB"), (await Order(0), await Order(1)));
    }

    [Fact]
    public async Task Simultaneous_additions_do_not_lose_cards()
    {
        var alice = await app.SignInAsync("alice");
        var board = await NewBoard(alice, "Busy", "One");

        await Task.WhenAll(Enumerable.Range(0, 10).Select(i => NewCard(alice, board, board.Lists[0], $"Card {i}")));

        Assert.Equal(10, (await Board(alice, board.Id)).Lists[0].Cards.Count);
    }

    [Fact]
    public async Task Saving_over_someone_elses_edit_is_refused()
    {
        var alice = await app.SignInAsync("alice");
        var board = await NewBoard(alice, "Conflict", "One");
        var card = await NewCard(alice, board, board.Lists[0], "Original");
        var url = $"api/boards/{board.Id}/cards/{card.Id}";

        (await alice.PutAsJsonAsync(url, Edit(card) with { Title = "First" })).EnsureSuccessStatusCode();
        var stale = await alice.PutAsJsonAsync(url, Edit(card) with { Title = "Second" });

        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Equal("First", (await Board(alice, board.Id)).Lists[0].Cards[0].Title);
    }

    [Fact]
    public async Task A_list_change_does_not_undo_someone_elses_move()
    {
        var alice = await app.SignInAsync("alice");
        var board = await NewBoard(alice, "Moves", "One", "Two", "Three");
        var (one, two, three) = (board.Lists[0].Id, board.Lists[1].Id, board.Lists[2].Id);
        var card = await NewCard(alice, board, board.Lists[0], "Card");
        var url = $"api/boards/{board.Id}/cards/{card.Id}";
        (await alice.PostAsJsonAsync($"{url}/move", new MoveCardRequest(two, null))).EnsureSuccessStatusCode();

        var refused = await alice.PutAsJsonAsync(url, Edit(card) with { ListId = three, FromListId = one });
        // Editing without choosing a list leaves the card where the other person put it.
        (await alice.PutAsJsonAsync(url, Edit(card) with { Title = "Renamed" })).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("Renamed", Assert.Single((await Board(alice, board.Id)).Lists[1].Cards).Title);
    }

    [Fact]
    public async Task A_removed_card_is_archived_and_can_be_restored_with_everything_on_it()
    {
        var alice = await app.SignInAsync("alice");
        var board = await NewBoard(alice, "Archive", "One");
        var url = $"api/boards/{board.Id}";
        var first = await NewCard(alice, board, board.Lists[0], "First");
        await NewCard(alice, board, board.Lists[0], "Second");
        (await alice.PutAsJsonAsync($"{url}/cards/{first.Id}", Edit(first) with
        {
            Description = "Keep me",
            LabelIds = [board.Labels[0].Id],
            Checklist = [new ChecklistItemDto(Guid.Empty, "Step", true)],
        })).EnsureSuccessStatusCode();
        var edited = (await Board(alice, board.Id)).Lists[0].Cards[0];

        (await alice.PostAsync($"{url}/cards/{first.Id}/archive", null)).EnsureSuccessStatusCode();

        Assert.Equal("Second", Assert.Single((await Board(alice, board.Id)).Lists[0].Cards).Title);
        var archived = Assert.Single((await alice.GetFromJsonAsync<List<ArchivedCardDto>>($"{url}/archive"))!);
        Assert.Equal(("First", "One", "Keep me"), (archived.Title, archived.ListName, archived.Description));
        var stale = await alice.PutAsJsonAsync($"{url}/cards/{first.Id}", Edit(edited));
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);

        (await alice.PostAsync($"{url}/cards/{first.Id}/restore", null)).EnsureSuccessStatusCode();

        var cards = (await Board(alice, board.Id)).Lists[0].Cards;
        Assert.Equal(["Second", "First"], cards.Select(c => c.Title));
        Assert.Equal("Step", Assert.Single(cards[1].Checklist).Text);
        Assert.Single(cards[1].LabelIds);
        Assert.Empty((await alice.GetFromJsonAsync<List<ArchivedCardDto>>($"{url}/archive"))!);
    }

    [Fact]
    public async Task Only_the_owner_can_delete_a_board_and_it_can_be_restored()
    {
        var alice = await app.SignInAsync("alice");
        var board = await NewBoard(alice, "Short lived", "One");
        await NewCard(alice, board, board.Lists[0], "Card");
        var url = $"api/boards/{board.Id}";
        (await alice.PostAsJsonAsync($"{url}/members", new AddMemberRequest("carol@example.test"))).EnsureSuccessStatusCode();
        var carol = await app.SignInAsync("carol");

        Assert.Equal(HttpStatusCode.Forbidden, (await carol.DeleteAsync(url)).StatusCode);
        (await alice.DeleteAsync(url)).EnsureSuccessStatusCode();

        foreach (var client in new[] { alice, carol })
        {
            Assert.DoesNotContain(await Boards(client), b => b.Id == board.Id);
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(url)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync($"{url}/lists", new NameRequest("x"))).StatusCode);
        }
        Assert.Empty((await carol.GetFromJsonAsync<List<DeletedBoardDto>>("api/boards/deleted"))!);
        Assert.Equal(HttpStatusCode.NotFound, (await carol.PostAsync($"{url}/restore", null)).StatusCode);
        Assert.Contains((await alice.GetFromJsonAsync<List<DeletedBoardDto>>("api/boards/deleted"))!, b => b.Id == board.Id);

        (await alice.PostAsync($"{url}/restore", null)).EnsureSuccessStatusCode();

        Assert.Single((await Board(carol, board.Id)).Lists[0].Cards);
    }

    [Fact]
    public async Task Only_the_owner_manages_members_and_removal_hides_assignments()
    {
        var alice = await app.SignInAsync("alice");
        var board = await NewBoard(alice, "Team", "One");
        var url = $"api/boards/{board.Id}";
        (await alice.PostAsJsonAsync($"{url}/members", new AddMemberRequest("CAROL@example.test"))).EnsureSuccessStatusCode();
        var carol = await app.SignInAsync("carol");
        var carolId = (await carol.GetFromJsonAsync<UserDto>("api/auth/me"))!.Id;
        var card = await NewCard(carol, board, board.Lists[0], "Work");
        (await carol.PutAsJsonAsync($"{url}/cards/{card.Id}", Edit(card) with { AssigneeIds = [carolId] })).EnsureSuccessStatusCode();

        var byMember = await carol.PostAsJsonAsync($"{url}/members", new AddMemberRequest("bob@example.test"));
        Assert.Equal(HttpStatusCode.Forbidden, byMember.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await alice.DeleteAsync($"{url}/members/{board.OwnerId}")).StatusCode);

        (await alice.DeleteAsync($"{url}/members/{carolId}")).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.NotFound, (await carol.GetAsync(url)).StatusCode);
        var hidden = (await Board(alice, board.Id)).Lists[0].Cards[0];
        Assert.Empty(hidden.AssigneeIds);

        // An edit made meanwhile does not drop the hidden assignment, which returns with the member.
        (await alice.PutAsJsonAsync($"{url}/cards/{card.Id}", Edit(hidden))).EnsureSuccessStatusCode();
        (await alice.PostAsJsonAsync($"{url}/members", new AddMemberRequest("carol@example.test"))).EnsureSuccessStatusCode();
        Assert.Equal([carolId], (await Board(alice, board.Id)).Lists[0].Cards[0].AssigneeIds);
    }

    private static SaveCardRequest Edit(CardDto card) => new(
        card.Title, card.Description, card.DueDate, card.LabelIds, card.AssigneeIds, card.Checklist, null, null, card.Version);

    private static async Task<List<BoardSummaryDto>> Boards(HttpClient client) =>
        (await client.GetFromJsonAsync<List<BoardSummaryDto>>("api/boards"))!;

    private static async Task<BoardDto> Board(HttpClient client, Guid id) =>
        (await client.GetFromJsonAsync<BoardDto>($"api/boards/{id}"))!;

    private static async Task<BoardDto> NewBoard(HttpClient client, string name, params string[] lists)
    {
        var response = await client.PostAsJsonAsync("api/boards", new NameRequest(name));
        var id = (await response.Content.ReadFromJsonAsync<BoardSummaryDto>())!.Id;
        foreach (var list in lists)
            (await client.PostAsJsonAsync($"api/boards/{id}/lists", new NameRequest(list))).EnsureSuccessStatusCode();
        return await Board(client, id);
    }

    private static async Task<CardDto> NewCard(HttpClient client, BoardDto board, ListDto list, string title)
    {
        (await client.PostAsJsonAsync($"api/boards/{board.Id}/lists/{list.Id}/cards", new CreateCardRequest(title))).EnsureSuccessStatusCode();
        return (await Board(client, board.Id)).Lists.Single(l => l.Id == list.Id).Cards.First(c => c.Title == title);
    }
}
