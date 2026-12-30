using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Contracts;
using TaskBoard.Server.Data;

namespace TaskBoard.Tests;

/// <summary>Sign-in, and who may see or change what.</summary>
public sealed class AccessTests(PostgresServer postgres)
{
    private static readonly Guid Any = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static TheoryData<string, string> EveryBoardRoute(string boardId, string listId, string cardId, string userId)
    {
        var board = $"/api/boards/{boardId}";
        return new()
        {
            { "GET", board },
            { "POST", $"{board}/lists" },
            { "PUT", $"{board}/lists/{listId}" },
            { "POST", $"{board}/lists/{listId}/move" },
            { "POST", $"{board}/lists/{listId}/cards" },
            { "PUT", $"{board}/cards/{cardId}" },
            { "POST", $"{board}/cards/{cardId}/move" },
            { "DELETE", $"{board}/cards/{cardId}" },
            { "POST", $"{board}/labels" },
            { "POST", $"{board}/members" },
            { "DELETE", $"{board}/members/{userId}" },
        };
    }

    [Fact]
    public async Task Nothing_but_sign_in_works_without_signing_in()
    {
        await using var app = new TestApp(postgres.NewDatabase());
        var client = app.CreateAnonymousClient();

        var routes = EveryBoardRoute($"{Any}", $"{Any}", $"{Any}", $"{Any}")
            .Select(row => (Method: row.Data.Item1, Uri: row.Data.Item2))
            .Append(("GET", "/api/boards"))
            .Append(("POST", "/api/boards"))
            .Append(("GET", "/api/auth/me"))
            .Append(("POST", "/api/auth/logout"))
            .Append(("GET", "/api/does-not-exist"));

        foreach (var (method, uri) in routes)
        {
            object? body = method is "POST" or "PUT" ? new { name = "x" } : null;
            await client.AssertStatusAsync(HttpStatusCode.Unauthorized, new HttpMethod(method), uri, body);
        }
    }

    [Theory]
    [InlineData("alice@example.test", "wrong")]
    [InlineData("nobody@example.test", "Passw0rd!")]
    [InlineData("", "")]
    public async Task Sign_in_is_refused_for_wrong_credentials(string email, string password)
    {
        await using var app = new TestApp(postgres.NewDatabase());

        var response = await app.CreateAnonymousClient().PostAsJsonAsync(
            "/api/auth/login", new LoginRequest(email, password), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Repeated_wrong_passwords_lock_the_account_for_a_while()
    {
        await using var app = new TestApp(postgres.NewDatabase());
        var client = app.CreateAnonymousClient();
        for (var i = 0; i < 10; i++)
        {
            await client.AssertStatusAsync(
                HttpStatusCode.Unauthorized, HttpMethod.Post, "/api/auth/login",
                new LoginRequest("bob@example.test", "wrong"));
        }

        await client.AssertStatusAsync(
            HttpStatusCode.Unauthorized, HttpMethod.Post, "/api/auth/login",
            new LoginRequest("bob@example.test", "Passw0rd!"));
    }

    [Fact]
    public async Task Signing_out_ends_the_session()
    {
        await using var app = new TestApp(postgres.NewDatabase());
        var alice = await app.SignInAsync("alice");

        await alice.AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Post, "/api/auth/logout");

        await alice.AssertStatusAsync(HttpStatusCode.Unauthorized, HttpMethod.Get, "/api/boards");
    }

    [Fact]
    public async Task Changes_need_the_header_that_other_sites_cannot_send()
    {
        await using var app = new TestApp(postgres.NewDatabase());
        var alice = await app.SignInAsync("alice");
        alice.DefaultRequestHeaders.Remove(ApiHeaders.Name);

        await alice.AssertStatusAsync(
            HttpStatusCode.BadRequest, HttpMethod.Post, "/api/boards", new CreateBoardRequest("Forged"));
    }

    [Fact]
    public async Task People_who_are_not_members_cannot_see_or_change_a_board()
    {
        await using var app = new TestApp(postgres.NewDatabase());
        var alice = await app.SignInAsync("alice");
        var board = await alice.GetSeededBoardAsync();
        var carol = await app.SignInAsync("carol");

        Assert.Empty((await carol.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards", TestContext.Current.CancellationToken))!);

        var routes = EveryBoardRoute(
            $"{board.Id}", $"{board.Lists[0].Id}", $"{board.Lists[0].Cards[0].Id}", $"{board.Members[1].User.Id}");
        foreach (var row in routes)
        {
            var (method, uri) = (row.Data.Item1, row.Data.Item2);
            // A body that would be valid, so that only the missing membership can stop the request.
            object? body = method switch
            {
                "PUT" when uri.Contains("/cards/") => board.Lists[0].Cards[0].Unchanged(),
                "POST" when uri.EndsWith("/cards/" + board.Lists[0].Cards[0].Id + "/move") => new MoveCardRequest(board.Lists[1].Id, null),
                "POST" or "PUT" => new { name = "x", title = "x", email = "carol@example.test", color = "red", offset = 1 },
                _ => null,
            };
            await carol.AssertStatusAsync(HttpStatusCode.NotFound, new HttpMethod(method), uri, body);
        }

        Assert.Equivalent(board, await alice.GetBoardAsync(board.Id), strict: true);
    }

    [Fact]
    public async Task Ids_from_another_board_are_not_accepted()
    {
        await using var app = new TestApp(postgres.NewDatabase());
        var alice = await app.SignInAsync("alice");
        var target = await alice.GetSeededBoardAsync();
        var card = target.Card("Design the pricing page");
        var list = target.List("Backlog");

        // Carol has a board of her own and tries to reach Alice's cards and lists through it.
        var carol = await app.SignInAsync("carol");
        var created = await carol.SendForResponseAsync(HttpMethod.Post, "/api/boards", new CreateBoardRequest("Mine"));
        var mine = (await created.Content.ReadFromJsonAsync<BoardDto>(TestContext.Current.CancellationToken))!;
        mine = await carol.SendForBoardAsync(HttpMethod.Post, $"/api/boards/{mine.Id}/lists", new CreateListRequest("L"));
        mine = await carol.SendForBoardAsync(
            HttpMethod.Post, $"/api/boards/{mine.Id}/lists/{mine.Lists[0].Id}/cards", new CreateCardRequest("C"));
        var via = $"/api/boards/{mine.Id}";

        await carol.AssertStatusAsync(HttpStatusCode.NotFound, HttpMethod.Put, $"{via}/cards/{card.Id}", card.Unchanged());
        await carol.AssertStatusAsync(HttpStatusCode.NotFound, HttpMethod.Delete, $"{via}/cards/{card.Id}");
        await carol.AssertStatusAsync(
            HttpStatusCode.NotFound, HttpMethod.Post, $"{via}/cards/{card.Id}/move", new MoveCardRequest(mine.Lists[0].Id, null));
        await carol.AssertStatusAsync(
            HttpStatusCode.NotFound, HttpMethod.Post, $"{via}/cards/{mine.Lists[0].Cards[0].Id}/move", new MoveCardRequest(list.Id, null));
        await carol.AssertStatusAsync(
            HttpStatusCode.NotFound, HttpMethod.Post, $"{via}/lists/{list.Id}/cards", new CreateCardRequest("Intruder"));
        await carol.AssertStatusAsync(
            HttpStatusCode.NotFound, HttpMethod.Put, $"{via}/lists/{list.Id}", new RenameListRequest("Hijacked"));

        // Nor can her own card be given another board's list or labels.
        var own = mine.Lists[0].Cards[0];
        await carol.AssertStatusAsync(
            HttpStatusCode.BadRequest, HttpMethod.Put, $"{via}/cards/{own.Id}", own.Unchanged() with { MoveToListId = list.Id });
        await carol.AssertStatusAsync(
            HttpStatusCode.BadRequest, HttpMethod.Put, $"{via}/cards/{own.Id}", own.Unchanged() with { LabelIds = [target.Labels[0].Id] });

        Assert.Equivalent(target, await alice.GetBoardAsync(target.Id), strict: true);
    }

    [Fact]
    public async Task A_change_already_under_way_fails_if_its_sender_is_removed_first()
    {
        await using var app = new TestApp(postgres.NewDatabase());
        var bob = await app.SignInAsync("bob");
        var board = await bob.GetSeededBoardAsync();
        var bobId = board.Members.Single(m => !m.IsOwner).User.Id;
        var cancel = TestContext.Current.CancellationToken;

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Stand in for the owner's removal request: hold the board's lock while Bob's change arrives.
        await using var removal = await db.Database.BeginTransactionAsync(cancel);
        await db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Boards" WHERE "Id" = {board.Id} FOR UPDATE""", cancel);
        var change = bob.SendForResponseAsync(
            HttpMethod.Post, $"/api/boards/{board.Id}/lists", new CreateListRequest("Too late"));
        await Task.Delay(TimeSpan.FromSeconds(1), cancel);
        Assert.False(change.IsCompleted);

        await db.BoardMembers.Where(m => m.UserId == bobId).ExecuteDeleteAsync(cancel);
        await removal.CommitAsync(cancel);

        Assert.Equal(HttpStatusCode.NotFound, (await change).StatusCode);
    }

    [Fact]
    public async Task Only_the_owner_manages_members_and_removal_takes_away_access_and_assignments()
    {
        await using var app = new TestApp(postgres.NewDatabase());
        var alice = await app.SignInAsync("alice");
        var bob = await app.SignInAsync("bob");
        var board = await alice.GetSeededBoardAsync();
        var members = $"/api/boards/{board.Id}/members";
        var aliceId = board.Members.Single(m => m.IsOwner).User.Id;
        var bobId = board.Members.Single(m => !m.IsOwner).User.Id;

        await bob.AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Post, members, new AddMemberRequest("carol@example.test"));
        await bob.AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Delete, $"{members}/{aliceId}");
        await alice.AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Delete, $"{members}/{aliceId}");
        await alice.AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Post, members, new AddMemberRequest("nobody@example.test"));
        await alice.AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Post, members, new AddMemberRequest("bob@example.test"));

        var carol = await app.SignInAsync("carol");
        await alice.SendForBoardAsync(HttpMethod.Post, members, new AddMemberRequest("carol@example.test"));
        await carol.GetBoardAsync(board.Id);

        var after = await alice.SendForBoardAsync(HttpMethod.Delete, $"{members}/{bobId}");

        Assert.DoesNotContain(after.Members, m => m.User.Id == bobId);
        Assert.DoesNotContain(after.Lists.SelectMany(l => l.Cards), c => c.AssigneeIds.Contains(bobId));
        await bob.AssertStatusAsync(HttpStatusCode.NotFound, HttpMethod.Get, $"/api/boards/{board.Id}");
    }
}
