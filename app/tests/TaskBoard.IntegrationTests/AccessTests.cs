using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using Xunit;

namespace TaskBoard.IntegrationTests;

public sealed class AccessTests(PostgresFixture postgres) : ApiTest(postgres)
{
    /// <summary>Every endpoint that concerns one board, with a body that would be accepted from its owner.</summary>
    private static IEnumerable<(HttpMethod Method, string Url, object? Body)> BoardRequests(BoardDto board)
    {
        var url = $"/api/boards/{board.Id}";
        var list = board.Lists[0];
        var card = list.Cards[0];
        var member = board.Members.Single(m => m.Role == BoardRole.Member);

        yield return (HttpMethod.Get, url, null);
        yield return (HttpMethod.Delete, url, null);
        yield return (HttpMethod.Post, $"{url}/lists", new CreateListRequest("Mine now"));
        yield return (HttpMethod.Put, $"{url}/lists/{list.Id}", new RenameListRequest("Mine now"));
        yield return (HttpMethod.Post, $"{url}/lists/{list.Id}/move", new MoveListRequest(3));
        yield return (HttpMethod.Post, $"{url}/lists/{list.Id}/cards", new CreateCardRequest("Mine now"));
        yield return (HttpMethod.Put, $"{url}/cards/{card.Id}", Unchanged(board, card) with { Title = "Mine now" });
        yield return (HttpMethod.Post, $"{url}/cards/{card.Id}/move", Move(card, board.Lists[1].Id));
        yield return (HttpMethod.Post, $"{url}/cards/{card.Id}/archive", Seen(card));
        yield return (HttpMethod.Post, $"{url}/cards/{card.Id}/restore", null);
        yield return (HttpMethod.Get, $"{url}/archived-cards", null);
        yield return (HttpMethod.Post, $"{url}/labels", new CreateLabelRequest("Mine now", LabelColor.Pink));
        yield return (HttpMethod.Put, $"{url}/labels/{board.Labels[0].Id}", new RenameLabelRequest("Mine now"));
        yield return (HttpMethod.Post, $"{url}/members", new AddMemberRequest(Carol));
        yield return (HttpMethod.Delete, $"{url}/members/{member.Id}", null);
    }

    private static async Task<HttpStatusCode> SendAsync(HttpClient client, HttpMethod method, string url, object? body)
    {
        using var request = new HttpRequestMessage(method, url)
        {
            Content = body is null ? null : JsonContent.Create(body, body.GetType()),
        };
        using var response = await client.SendAsync(request);
        return response.StatusCode;
    }

    private static string Snapshot(BoardDto board) => JsonSerializer.Serialize(board);

    [Fact]
    public async Task Nothing_is_available_without_signing_in()
    {
        var board = await SeededBoardAsync(await SignInAsync(Alice));
        var anonymous = Anonymous(App);

        var requests = BoardRequests(board).Concat(
        [
            (HttpMethod.Get, "/api/boards", null),
            (HttpMethod.Post, "/api/boards", new CreateBoardRequest("Anonymous")),
            (HttpMethod.Get, "/api/auth/me", null),
            (HttpMethod.Get, "/api/no-such-thing", null),
        ]);

        foreach (var (method, url, body) in requests)
        {
            var status = await SendAsync(anonymous, method, url, body);
            Assert.True(status == HttpStatusCode.Unauthorized, $"{method} {url} answered {status}");
        }
    }

    [Fact]
    public async Task Non_members_can_neither_see_nor_change_a_board()
    {
        var alice = await SignInAsync(Alice);
        var board = await SeededBoardAsync(alice);
        var carol = await SignInAsync(Carol);

        foreach (var (method, url, body) in BoardRequests(board))
        {
            var status = await SendAsync(carol, method, url, body);
            Assert.True(status == HttpStatusCode.NotFound, $"{method} {url} answered {status}");
        }

        Assert.Equal(Snapshot(board), Snapshot(await SeededBoardAsync(alice)));
    }

    [Fact]
    public async Task Ids_from_another_board_are_refused()
    {
        var alice = await SignInAsync(Alice);
        var target = await SeededBoardAsync(alice);
        var list = target.Lists[0];
        var card = list.Cards[0];

        // Carol has a board of her own and tries to reach into Alice's through it.
        var carol = await SignInAsync(Carol);
        var created = await carol.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Carol's"));
        var own = (await created.Content.ReadFromJsonAsync<BoardDto>())!;
        var url = $"/api/boards/{own.Id}";
        own = await ReadBoardAsync(await carol.PostAsJsonAsync($"{url}/lists", new CreateListRequest("Hers")));
        own = await ReadBoardAsync(await carol.PostAsJsonAsync($"{url}/lists/{own.Lists[0].Id}/cards", new CreateCardRequest("Her card")));
        var hers = own.Lists[0].Cards[0];

        (HttpMethod, string, object?, HttpStatusCode)[] attempts =
        [
            (HttpMethod.Put, $"{url}/lists/{list.Id}", new RenameListRequest("x"), HttpStatusCode.NotFound),
            (HttpMethod.Post, $"{url}/lists/{list.Id}/move", new MoveListRequest(0), HttpStatusCode.NotFound),
            (HttpMethod.Post, $"{url}/lists/{list.Id}/cards", new CreateCardRequest("x"), HttpStatusCode.NotFound),
            (HttpMethod.Put, $"{url}/cards/{card.Id}", Unchanged(target, card), HttpStatusCode.NotFound),
            (HttpMethod.Post, $"{url}/cards/{card.Id}/move", Move(card, own.Lists[0].Id), HttpStatusCode.NotFound),
            (HttpMethod.Post, $"{url}/cards/{card.Id}/archive", Seen(card), HttpStatusCode.NotFound),
            (HttpMethod.Post, $"{url}/cards/{card.Id}/restore", null, HttpStatusCode.NotFound),
            (HttpMethod.Put, $"{url}/labels/{target.Labels[0].Id}", new RenameLabelRequest("x"), HttpStatusCode.NotFound),
            (HttpMethod.Post, $"{url}/cards/{hers.Id}/move", Move(hers, list.Id), HttpStatusCode.NotFound),
            (HttpMethod.Put, $"{url}/cards/{hers.Id}", Unchanged(own, hers) with { MoveToListId = list.Id }, HttpStatusCode.BadRequest),
            (HttpMethod.Put, $"{url}/cards/{hers.Id}", Unchanged(own, hers) with { LabelIds = [target.Labels[0].Id] }, HttpStatusCode.BadRequest),
            (HttpMethod.Put, $"{url}/cards/{hers.Id}", Unchanged(own, hers) with { AssigneeIds = [target.Members[0].Id] }, HttpStatusCode.BadRequest),
            (HttpMethod.Put, $"{url}/cards/{hers.Id}", Unchanged(own, hers) with { Checklist = [Card(target, "Design the pricing page").Checklist[0]] }, HttpStatusCode.BadRequest),
        ];

        foreach (var (method, attempt, body, expected) in attempts)
        {
            var status = await SendAsync(carol, method, attempt, body);
            Assert.True(status == expected, $"{method} {attempt} answered {status}");
        }

        Assert.Equal(Snapshot(target), Snapshot(await SeededBoardAsync(alice)));
    }

    [Fact]
    public async Task Changes_need_the_header_that_other_sites_cannot_send()
    {
        var forged = App.CreateClient();
        var login = await forged.PostAsJsonAsync("/api/auth/login", new LoginRequest(Alice, "Passw0rd!"));
        Assert.Equal(HttpStatusCode.BadRequest, login.StatusCode);

        var alice = await SignInAsync(Alice);
        alice.DefaultRequestHeaders.Remove(ApiHeaders.Csrf);
        Assert.Equal(HttpStatusCode.BadRequest, (await alice.PostAsync("/api/auth/logout", null)).StatusCode);
    }

    [Theory]
    [InlineData(Alice, "wrong")]
    [InlineData("nobody@example.test", "Passw0rd!")]
    [InlineData("", "")]
    public async Task Sign_in_refuses_wrong_credentials(string email, string password)
    {
        var response = await Anonymous(App).PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("Wrong email or password.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Signing_out_ends_the_session()
    {
        var alice = await SignInAsync(Alice);

        (await alice.PostAsync("/api/auth/logout", null)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Unauthorized, (await alice.GetAsync("/api/boards")).StatusCode);
    }

    [Fact]
    public async Task Only_the_owner_manages_members_and_deletes_the_board()
    {
        var (alice, board, url) = await ArrangeAsync();
        var bob = await SignInAsync(Bob);
        var owner = board.Members.Single(m => m.Role == BoardRole.Owner);

        Assert.Equal(HttpStatusCode.Forbidden, (await bob.PostAsJsonAsync($"{url}/members", new AddMemberRequest(Carol))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await bob.DeleteAsync($"{url}/members/{owner.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await bob.DeleteAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await alice.DeleteAsync($"{url}/members/{owner.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await alice.PostAsJsonAsync($"{url}/members", new AddMemberRequest("who@example.test"))).StatusCode);

        Assert.Equal(Snapshot(board), Snapshot(await SeededBoardAsync(alice)));
    }

    [Fact]
    public async Task Members_can_do_everything_else()
    {
        var (_, board, url) = await ArrangeAsync();
        var bob = await SignInAsync(Bob);
        var list = List(board, "Review");
        var card = Card(board, "Write the redirect map");

        async Task SucceedsAsync(HttpMethod method, string address, object? body = null)
        {
            var status = await SendAsync(bob, method, address, body);
            Assert.True(status == HttpStatusCode.OK, $"{method} {address} answered {status}");
        }

        await SucceedsAsync(HttpMethod.Post, $"{url}/lists", new CreateListRequest("Bob's"));
        await SucceedsAsync(HttpMethod.Put, $"{url}/lists/{list.Id}", new RenameListRequest("Checking"));
        await SucceedsAsync(HttpMethod.Post, $"{url}/lists/{list.Id}/move", new MoveListRequest(0));
        await SucceedsAsync(HttpMethod.Post, $"{url}/lists/{list.Id}/cards", new CreateCardRequest("Bob's card"));
        await SucceedsAsync(HttpMethod.Put, $"{url}/cards/{card.Id}", Unchanged(board, card) with { Title = "Redirects" });
        await SucceedsAsync(HttpMethod.Post, $"{url}/cards/{card.Id}/move", Move(card, list.Id));
        await SucceedsAsync(HttpMethod.Post, $"{url}/cards/{card.Id}/archive", new ArchiveCardRequest(card.Version + 1, card.MoveCount + 1));
        await SucceedsAsync(HttpMethod.Get, $"{url}/archived-cards");
        await SucceedsAsync(HttpMethod.Post, $"{url}/cards/{card.Id}/restore");
        await SucceedsAsync(HttpMethod.Post, $"{url}/labels", new CreateLabelRequest("Urgent", LabelColor.Pink));
        await SucceedsAsync(HttpMethod.Put, $"{url}/labels/{board.Labels[0].Id}", new RenameLabelRequest("Writing"));
    }

    [Fact]
    public async Task A_deleted_board_is_gone_for_everyone_but_stays_in_the_database()
    {
        var (alice, board, url) = await ArrangeAsync();
        var bob = await SignInAsync(Bob);

        Assert.Equal(HttpStatusCode.NoContent, (await alice.DeleteAsync(url)).StatusCode);

        foreach (var client in new[] { alice, bob })
        {
            Assert.Empty((await client.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards"))!);
            foreach (var (method, address, body) in BoardRequests(board))
            {
                var status = await SendAsync(client, method, address, body);
                Assert.True(status == HttpStatusCode.NotFound, $"{method} {address} answered {status}");
            }
        }

        var (deletedAt, cards) = await InDatabaseAsync(async db => (
            (await db.Boards.SingleAsync(b => b.Id == board.Id)).DeletedAt,
            await db.Cards.CountAsync(c => c.List!.BoardId == board.Id)));
        Assert.NotNull(deletedAt);
        Assert.Equal(8, cards);
    }

    [Fact]
    public async Task Adding_and_removing_a_member_opens_and_closes_the_board()
    {
        var (alice, board, url) = await ArrangeAsync();
        var carol = await SignInAsync(Carol);

        board = await ReadBoardAsync(await alice.PostAsJsonAsync($"{url}/members", new AddMemberRequest(" CAROL@example.test ")));
        Assert.Equal(HttpStatusCode.OK, (await carol.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await alice.PostAsJsonAsync($"{url}/members", new AddMemberRequest(Carol))).StatusCode);

        var bob = board.Members.Single(m => m.Email == Bob);
        board = await ReadBoardAsync(await alice.DeleteAsync($"{url}/members/{bob.Id}"));
        Assert.DoesNotContain(board.Lists.SelectMany(l => l.Cards), c => c.AssigneeIds.Contains(bob.Id));
        Assert.Equal(HttpStatusCode.NotFound, (await (await SignInAsync(Bob)).GetAsync(url)).StatusCode);
    }
}
