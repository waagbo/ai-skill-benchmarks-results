using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Tests;

public sealed class ApiTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    // ----- seed data -----

    [Fact]
    public async Task The_seeded_board_matches_the_task_description()
    {
        var alice = await app.SignInAsync("alice");
        var boards = await alice.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards", Cancel);
        var board = await Board(alice, boards!.Single(b => b.Name == "Website relaunch").Id);

        Assert.Equal(["Backlog", "In progress", "Review", "Done"], board.Lists.Select(l => l.Name));
        Assert.Equal(["Alice Berg", "Bob Lind"], board.Members.Select(m => m.Name));
        Assert.Equal(BoardRole.Owner, board.Role);

        var blog = board.Lists[1].Cards[1];
        var today = DateOnly.FromDateTime(DateTime.Now);
        Assert.Equal("Move the blog to the new CMS", blog.Title);
        Assert.Equal(today.AddDays(-1), blog.DueDate);
        Assert.Equal(["Development", "Content"], blog.LabelIds.Select(id => board.Labels.Single(l => l.Id == id).Name));
        Assert.Equal((6, 9), (blog.Checklist.Count(i => i.IsDone), blog.Checklist.Count));
        Assert.Equal(2, blog.AssigneeIds.Count);
    }

    // ----- sign-in and access -----

    [Fact]
    public async Task Nothing_is_available_without_signing_in()
    {
        var anonymous = app.CreateAnonymousClient();
        var id = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/boards", Cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync($"/api/boards/{id}", Cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/auth/me", Cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await anonymous.PostAsJsonAsync("/api/boards", new CreateBoardRequest("x"), Cancel)).StatusCode);
    }

    [Fact]
    public async Task A_wrong_password_does_not_sign_in()
    {
        var client = app.CreateAnonymousClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login", new LoginRequest("bob@example.test", "wrong"), Cancel);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me", Cancel)).StatusCode);
    }

    [Fact]
    public async Task A_change_without_the_client_header_is_refused()
    {
        var alice = await app.SignInAsync("alice");
        alice.DefaultRequestHeaders.Remove(ApiHeaders.Client);

        var response = await alice.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Forged"), Cancel);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Only_members_can_see_or_change_a_board()
    {
        var alice = await app.SignInAsync("alice");
        var carol = await app.SignInAsync("carol");
        var board = await NewBoard(alice, ["card"]);
        var list = board.Lists[0];
        var card = list.Cards[0];
        var url = $"/api/boards/{board.Id}";

        HttpResponseMessage[] refused =
        [
            await carol.GetAsync(url, Cancel),
            await carol.DeleteAsync(url, Cancel),
            await carol.PostAsJsonAsync($"{url}/lists", new CreateListRequest("x"), Cancel),
            await carol.PutAsJsonAsync($"{url}/lists/{list.Id}", new RenameListRequest("x"), Cancel),
            await carol.PostAsJsonAsync($"{url}/lists/{list.Id}/cards", new CreateCardRequest("x"), Cancel),
            await carol.PutAsJsonAsync($"{url}/cards/{card.Id}", Edit(card), Cancel),
            await carol.PostAsJsonAsync($"{url}/cards/{card.Id}/move", new MoveCardRequest(list.Id, null), Cancel),
            await carol.DeleteAsync($"{url}/cards/{card.Id}", Cancel),
            await carol.PostAsJsonAsync($"{url}/labels", new CreateLabelRequest("x", LabelColor.Teal), Cancel),
            await carol.PostAsJsonAsync($"{url}/members", new AddMemberRequest("carol@example.test"), Cancel),
        ];

        Assert.All(refused, response => Assert.Equal(HttpStatusCode.NotFound, response.StatusCode));
        Assert.DoesNotContain(
            (await carol.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards", Cancel))!, b => b.Id == board.Id);
    }

    [Fact]
    public async Task A_member_cannot_reach_another_board_through_their_own()
    {
        var alice = await app.SignInAsync("alice");
        var bob = await app.SignInAsync("bob");
        var private_ = await NewBoard(alice, ["secret"]);
        var bobs = await NewBoard(bob, ["mine"]);

        var response = await bob.PostAsJsonAsync(
            $"/api/boards/{bobs.Id}/cards/{private_.Lists[0].Cards[0].Id}/move",
            new MoveCardRequest(bobs.Lists[0].Id, null),
            Cancel);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Single((await Board(alice, private_.Id)).Lists[0].Cards);
    }

    [Fact]
    public async Task The_owner_manages_members_and_deletes_the_board_and_others_do_not()
    {
        var alice = await app.SignInAsync("alice");
        var bob = await app.SignInAsync("bob");
        var board = await NewBoard(alice, ["card"]);
        var url = $"/api/boards/{board.Id}";
        board = await Ok(alice.PostAsJsonAsync($"{url}/members", new AddMemberRequest("bob@example.test"), Cancel));
        var aliceId = board.Members.Single(m => m.Role == BoardRole.Owner).Id;

        Assert.Equal(HttpStatusCode.Forbidden,
            (await bob.PostAsJsonAsync($"{url}/members", new AddMemberRequest("carol@example.test"), Cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await bob.DeleteAsync($"{url}/members/{aliceId}", Cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await bob.DeleteAsync(url, Cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await alice.DeleteAsync($"{url}/members/{aliceId}", Cancel)).StatusCode);

        // Everything else is open to a member.
        await Ok(bob.PostAsJsonAsync($"{url}/lists", new CreateListRequest("Bob's list"), Cancel));
        await Ok(bob.PostAsJsonAsync($"{url}/labels", new CreateLabelRequest("Bob's label", LabelColor.Pink), Cancel));

        Assert.Equal(HttpStatusCode.NoContent, (await alice.DeleteAsync(url, Cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await alice.GetAsync(url, Cancel)).StatusCode);
    }

    [Fact]
    public async Task Removing_a_member_ends_their_access_and_assignments()
    {
        var alice = await app.SignInAsync("alice");
        var bob = await app.SignInAsync("bob");
        var board = await NewBoard(alice, ["card"]);
        var url = $"/api/boards/{board.Id}";
        board = await Ok(alice.PostAsJsonAsync($"{url}/members", new AddMemberRequest("bob@example.test"), Cancel));
        var bobId = board.Members.Single(m => m.Name == "Bob Lind").Id;
        var card = board.Lists[0].Cards[0];
        await Ok(alice.PutAsJsonAsync($"{url}/cards/{card.Id}", Edit(card) with { AssigneeIds = [bobId] }, Cancel));

        board = await Ok(alice.DeleteAsync($"{url}/members/{bobId}", Cancel));

        Assert.Empty(board.Lists[0].Cards[0].AssigneeIds);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync(url, Cancel)).StatusCode);
    }

    // ----- cards -----

    [Fact]
    public async Task Cards_move_within_and_between_lists()
    {
        var alice = await app.SignInAsync("alice");
        var board = await NewBoard(alice, ["a", "b", "c"], ["d"]);
        var (from, to) = (board.Lists[0], board.Lists[1]);
        Guid Card(string title) => board.Lists.SelectMany(l => l.Cards).Single(c => c.Title == title).Id;
        Task<BoardDto> Move(string title, Guid list, Guid? before) => Ok(alice.PostAsJsonAsync(
            $"/api/boards/{board.Id}/cards/{Card(title)}/move", new MoveCardRequest(list, before), Cancel));

        Assert.Equal("cab|d", Titles(await Move("c", from.Id, Card("a"))));
        Assert.Equal("abc|d", Titles(await Move("c", from.Id, null)));
        Assert.Equal("ac|bd", Titles(await Move("b", to.Id, Card("d"))));
        Assert.Equal("a|bdc", Titles(await Move("c", to.Id, null)));
        // A card that has meanwhile left the list cannot be a place to insert before.
        Assert.Equal("|bdca", Titles(await Move("a", to.Id, Guid.NewGuid())));
    }

    [Fact]
    public async Task Simultaneous_moves_leave_a_consistent_order()
    {
        var alice = await app.SignInAsync("alice");
        var titles = Enumerable.Range(0, 12).Select(i => $"c{i}").ToArray();
        var board = await NewBoard(alice, titles, []);
        var target = board.Lists[1].Id;

        var responses = await Task.WhenAll(board.Lists[0].Cards.Select(card => alice.PostAsJsonAsync(
            $"/api/boards/{board.Id}/cards/{card.Id}/move", new MoveCardRequest(target, null), Cancel)));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        var after = await Board(alice, board.Id);
        Assert.Empty(after.Lists[0].Cards);
        Assert.Equal(titles.Order(), after.Lists[1].Cards.Select(c => c.Title).Order());

        // No two cards may share a place; that is what locking the board is for.
        await using var scope = app.Services.CreateAsyncScope();
        var positions = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Cards
            .Where(c => c.ListId == target)
            .Select(c => c.Position)
            .ToListAsync(Cancel);
        Assert.Equal(Enumerable.Range(0, titles.Length), positions.Order());
    }

    [Fact]
    public async Task An_edit_stores_every_field()
    {
        var alice = await app.SignInAsync("alice");
        var board = await NewBoard(alice, ["card"], []);
        var card = board.Lists[0].Cards[0];
        var url = $"/api/boards/{board.Id}/cards/{card.Id}";
        var label = board.Labels[0].Id;
        var me = board.Members[0].Id;

        board = await Ok(alice.PutAsJsonAsync(url, new UpdateCardRequest(
            "  New title ", "Line one\r\nLine two", new DateOnly(2027, 2, 3), [label], [me],
            [new(null, "first", true), new(null, "second", false)], board.Lists[1].Id, card.Version), Cancel));

        var saved = Assert.Single(board.Lists[1].Cards);
        Assert.Equal(("New title", "Line one\nLine two", new DateOnly(2027, 2, 3)), (saved.Title, saved.Description, saved.DueDate));
        Assert.Equal([label], saved.LabelIds);
        Assert.Equal([me], saved.AssigneeIds);
        Assert.Equal(["first", "second"], saved.Checklist.Select(i => i.Text));

        // Keep one item, change it, drop the other and add a new one in front.
        var second = saved.Checklist[1];
        board = await Ok(alice.PutAsJsonAsync(url, Edit(saved) with
        {
            Checklist = [new(null, "zeroth", false), new(second.Id, "second, done", true)],
            LabelIds = [],
            DueDate = null,
        }, Cancel));

        saved = Assert.Single(board.Lists[1].Cards);
        Assert.Equal(["zeroth", "second, done"], saved.Checklist.Select(i => i.Text));
        Assert.Equal(second.Id, saved.Checklist[1].Id);
        Assert.Empty(saved.LabelIds);
        Assert.Null(saved.DueDate);
    }

    [Fact]
    public async Task An_edit_of_a_card_that_has_changed_meanwhile_is_refused()
    {
        var alice = await app.SignInAsync("alice");
        var board = await NewBoard(alice, ["card"]);
        var card = board.Lists[0].Cards[0];
        var url = $"/api/boards/{board.Id}/cards/{card.Id}";
        await Ok(alice.PutAsJsonAsync(url, Edit(card) with { Title = "first edit" }, Cancel));

        var response = await alice.PutAsJsonAsync(url, Edit(card) with { Title = "stale edit" }, Cancel);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("first edit", (await Board(alice, board.Id)).Lists[0].Cards[0].Title);
    }

    [Fact]
    public async Task A_refused_edit_changes_nothing()
    {
        var alice = await app.SignInAsync("alice");
        var board = await NewBoard(alice, ["card"]);
        var card = board.Lists[0].Cards[0];
        var url = $"/api/boards/{board.Id}/cards/{card.Id}";

        UpdateCardRequest[] invalid =
        [
            Edit(card) with { Title = "  " },
            Edit(card) with { LabelIds = [Guid.NewGuid()] },
            Edit(card) with { AssigneeIds = [Guid.NewGuid()] },
            Edit(card) with { Title = "changed", Checklist = [new(null, "", false)] },
            Edit(card) with { Title = "changed", Checklist = [null!] },
        ];
        foreach (var request in invalid)
        {
            var response = await alice.PutAsJsonAsync(url, request, Cancel);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        Assert.Equal("card", (await Board(alice, board.Id)).Lists[0].Cards[0].Title);
    }

    // ----- lists and labels -----

    [Fact]
    public async Task Lists_can_be_reordered()
    {
        var alice = await app.SignInAsync("alice");
        var board = await NewBoard(alice, [], [], []);

        board = await Ok(alice.PostAsJsonAsync(
            $"/api/boards/{board.Id}/lists/{board.Lists[2].Id}/move", new MoveListRequest(0), Cancel));

        Assert.Equal(["L3", "L1", "L2"], board.Lists.Select(l => l.Name));
    }

    [Fact]
    public async Task Label_names_are_unique_on_a_board()
    {
        var alice = await app.SignInAsync("alice");
        var board = await NewBoard(alice);
        var url = $"/api/boards/{board.Id}/labels";
        Assert.Equal(["Content", "Design", "Development", "Marketing", "Research"], board.Labels.Select(l => l.Name));

        var add = await alice.PostAsJsonAsync(url, new CreateLabelRequest("design", LabelColor.Blue), Cancel);
        var rename = await alice.PutAsJsonAsync($"{url}/{board.Labels[0].Id}", new RenameLabelRequest("DESIGN"), Cancel);

        Assert.Equal(HttpStatusCode.Conflict, add.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, rename.StatusCode);
    }

    // ----- helpers -----

    private static async Task<BoardDto> Board(HttpClient client, Guid id) =>
        (await client.GetFromJsonAsync<BoardDto>($"/api/boards/{id}", Cancel))!;

    private static async Task<BoardDto> Ok(Task<HttpResponseMessage> request)
    {
        var response = await request;
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<BoardDto>(Cancel))!;
    }

    /// <summary>A board with lists L1, L2 … holding cards with the given titles.</summary>
    private static async Task<BoardDto> NewBoard(HttpClient owner, params string[][] lists)
    {
        var created = await owner.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Test board"), Cancel);
        var id = (await created.Content.ReadFromJsonAsync<CreatedBoardDto>(Cancel))!.Id;
        var board = await Board(owner, id);
        for (var i = 0; i < lists.Length; i++)
        {
            board = await Ok(owner.PostAsJsonAsync($"/api/boards/{id}/lists", new CreateListRequest($"L{i + 1}"), Cancel));
            foreach (var title in lists[i])
            {
                board = await Ok(owner.PostAsJsonAsync(
                    $"/api/boards/{id}/lists/{board.Lists[i].Id}/cards", new CreateCardRequest(title), Cancel));
            }
        }

        return board;
    }

    private static UpdateCardRequest Edit(CardDto card) => new(
        card.Title, card.Description, card.DueDate, card.LabelIds, card.AssigneeIds,
        card.Checklist.Select(i => new ChecklistItemInput(i.Id, i.Text, i.IsDone)).ToList(),
        MoveToListId: null, card.Version);

    private static string Titles(BoardDto board) =>
        string.Join('|', board.Lists.Select(l => string.Concat(l.Cards.Select(c => c.Title))));
}
