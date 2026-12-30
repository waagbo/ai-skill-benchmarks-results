using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;

namespace TaskBoard.Tests;

public sealed class ApiTests(PostgresServer postgres) : IAsyncLifetime
{
    private readonly string _database = postgres.NewDatabase();
    private TestApp _app = null!;

    public ValueTask InitializeAsync()
    {
        _app = new TestApp(_database);
        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync() => await _app.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // Seed data

    [Fact]
    public async Task The_seeded_board_matches_the_task_description()
    {
        var alice = await _app.SignedIn("alice");
        var board = await alice.SeededBoard();
        var today = DateOnly.FromDateTime(DateTime.Now);

        Assert.Equal("Website relaunch", board.Name);
        Assert.Equal(["Alice Berg", "Bob Lind"], board.Members.Select(m => m.Name));
        Assert.Equal("Alice Berg", board.Members.Single(m => m.Id == board.OwnerId).Name);
        Assert.Equal(["Backlog", "In progress", "Review", "Done"], board.Lists.Select(l => l.Name));

        string Row(CardDto c) => string.Join(" | ",
            c.Title,
            string.Join(", ", c.LabelIds.Select(id => board.Labels.Single(l => l.Id == id).Name)),
            c.DueDate is { } due ? (due.DayNumber - today.DayNumber).ToString() : "",
            c.Checklist.Count > 0 ? $"{c.Checklist.Count(i => i.Done)} of {c.Checklist.Count}" : "",
            string.Join(", ", c.AssigneeIds.Select(id => board.Members.Single(m => m.Id == id).Name.Split(' ')[0]).Order()));

        Assert.Equal(
            [
                "Write the redirect map | Content |  |  | ",
                "Choose an analytics tool | Research | 14 |  | Bob",
                "Collect customer quotes | Content, Marketing |  | 0 of 4 | ",
                "Design the pricing page | Design | 2 | 3 of 5 | Alice",
                "Move the blog to the new CMS | Development, Content | -1 | 6 of 9 | Alice, Bob",
                "Accessibility audit | Design, Research | 1 | 4 of 4 | Bob",
                "Contact form with spam filter | Development |  |  | Alice",
                "Set up the staging environment | Development |  | 3 of 3 | Bob",
            ],
            board.Lists.SelectMany(l => l.Cards).Select(Row));

        var carol = await _app.SignedIn("carol");
        Assert.Empty((await carol.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards", Ct))!);
    }

    [Fact]
    public async Task Changes_survive_a_restart_and_the_seed_runs_only_once()
    {
        var alice = await _app.SignedIn("alice");
        var board = await alice.SeededBoard();
        await alice.PostAsJsonAsync($"/api/boards/{board.Id}/lists", new NameRequest("Later"), Ct);

        await _app.DisposeAsync();
        _app = new TestApp(_database);

        var after = await (await _app.SignedIn("alice")).SeededBoard();
        Assert.Equal(["Backlog", "In progress", "Review", "Done", "Later"], after.Lists.Select(l => l.Name));
        Assert.Equal(8, after.Lists.Sum(l => l.Cards.Count));
    }

    // Security

    [Theory]
    [InlineData("GET", "/api/boards")]
    [InlineData("GET", "/api/auth/me")]
    [InlineData("GET", "/api/boards/00000000-0000-0000-0000-000000000000")]
    [InlineData("POST", "/api/boards")]
    public async Task Nothing_is_available_without_signing_in(string method, string url)
    {
        var response = await _app.Anonymous().SendAsync(new HttpRequestMessage(new HttpMethod(method), url), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_person_who_is_not_a_member_can_neither_see_nor_change_a_board()
    {
        var alice = await _app.SignedIn("alice");
        var board = await alice.SeededBoard();
        var card = board.Card("Write the redirect map");
        var list = board.List("Backlog");
        var carol = await _app.SignedIn("carol");
        var url = $"/api/boards/{board.Id}";

        HttpResponseMessage[] responses =
        [
            await carol.GetAsync(url, Ct),
            await carol.DeleteAsync(url, Ct),
            await carol.PostAsJsonAsync($"{url}/members", new AddMemberRequest("carol@example.test"), Ct),
            await carol.PostAsJsonAsync($"{url}/labels", new LabelRequest("Mine", LabelColour.Blue), Ct),
            await carol.PostAsJsonAsync($"{url}/lists", new NameRequest("Mine"), Ct),
            await carol.PutAsJsonAsync($"{url}/lists/{list.Id}", new NameRequest("Mine"), Ct),
            await carol.PostAsJsonAsync($"{url}/lists/{list.Id}/cards", new CardTitleRequest("Mine"), Ct),
            await carol.PutAsJsonAsync($"{url}/cards/{card.Id}", card.Edit(list.Id), Ct),
            await carol.PostAsJsonAsync($"{url}/cards/{card.Id}/move", new MoveCardRequest(list.Id, 1, card.Version), Ct),
            await carol.DeleteAsync($"{url}/cards/{card.Id}?version={card.Version}", Ct),
        ];

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
    }

    [Fact]
    public async Task A_member_cannot_reach_another_board_through_their_own()
    {
        var alice = await _app.SignedIn("alice");
        var board = await alice.SeededBoard();
        var carol = await _app.SignedIn("carol");
        var own = (await (await carol.PostAsJsonAsync("/api/boards", new NameRequest("Carol's"), Ct)).Content.ReadFromJsonAsync<CreatedDto>(Ct))!;
        var card = board.Card("Write the redirect map");

        var response = await carol.DeleteAsync($"/api/boards/{own.Id}/cards/{card.Id}?version={card.Version}", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Only_the_owner_manages_members_and_deletes_the_board()
    {
        var bob = await _app.SignedIn("bob");
        var board = await bob.SeededBoard();
        var url = $"/api/boards/{board.Id}";

        Assert.Equal(HttpStatusCode.Forbidden, (await bob.PostAsJsonAsync($"{url}/members", new AddMemberRequest("carol@example.test"), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await bob.DeleteAsync($"{url}/members/{board.OwnerId}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await bob.DeleteAsync(url, Ct)).StatusCode);

        var alice = await _app.SignedIn("alice");
        Assert.True((await alice.PostAsJsonAsync($"{url}/members", new AddMemberRequest("Carol@Example.test"), Ct)).IsSuccessStatusCode);
        var carol = await _app.SignedIn("carol");
        Assert.Equal("Website relaunch", (await carol.SeededBoard()).Name);
        Assert.True((await alice.DeleteAsync(url, Ct)).IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync(url, Ct)).StatusCode);
    }

    [Fact]
    public async Task An_unknown_email_cannot_be_added_and_the_owner_cannot_be_removed()
    {
        var alice = await _app.SignedIn("alice");
        var board = await alice.SeededBoard();
        var url = $"/api/boards/{board.Id}/members";

        Assert.Equal(HttpStatusCode.BadRequest, (await alice.PostAsJsonAsync(url, new AddMemberRequest("nobody@example.test"), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await alice.DeleteAsync($"{url}/{board.OwnerId}", Ct)).StatusCode);
    }

    [Fact]
    public async Task Removing_a_member_takes_away_access_and_assignments()
    {
        var alice = await _app.SignedIn("alice");
        var bob = await _app.SignedIn("bob");
        var board = await alice.SeededBoard();
        var bobId = board.Members.Single(m => m.Name == "Bob Lind").Id;
        var version = board.Card("Choose an analytics tool").Version;

        await alice.DeleteAsync($"/api/boards/{board.Id}/members/{bobId}", Ct);

        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync($"/api/boards/{board.Id}", Ct)).StatusCode);
        var after = await alice.Board(board.Id);
        Assert.DoesNotContain(after.Lists.SelectMany(l => l.Cards), c => c.AssigneeIds.Contains(bobId));
        Assert.True(after.Card("Choose an analytics tool").Version > version, "an open card dialog must see the change");
    }

    [Fact]
    public async Task A_change_without_the_client_header_is_refused()
    {
        var alice = await _app.SignedIn("alice");
        alice.DefaultRequestHeaders.Remove(ApiHeaders.Client);

        var response = await alice.PostAsJsonAsync("/api/boards", new NameRequest("Forged"), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Answers_carry_security_headers()
    {
        var response = await _app.Anonymous().GetAsync("/api/auth/me", Ct);

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Contains("frame-ancestors 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
        Assert.True(response.Headers.CacheControl!.NoStore);
    }

    [Fact]
    public async Task Repeated_wrong_passwords_lock_the_account()
    {
        var client = _app.Anonymous();
        for (var i = 0; i < 5; i++)
        {
            await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("alice@example.test", "wrong"), Ct);
        }

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("alice@example.test", TestApp.Password), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // Cards, lists and labels

    [Fact]
    public async Task A_card_moves_within_and_between_lists()
    {
        var alice = await _app.SignedIn("alice");
        var board = await alice.SeededBoard();
        var card = board.Card("Write the redirect map");
        var url = $"/api/boards/{board.Id}/cards/{card.Id}/move";

        await alice.PostAsJsonAsync(url, new MoveCardRequest(board.List("Backlog").Id, 2, card.Version), Ct);
        board = await alice.Board(board.Id);
        Assert.Equal(["Choose an analytics tool", "Collect customer quotes", "Write the redirect map"], board.Titles("Backlog"));

        card = board.Card(card.Title);
        await alice.PostAsJsonAsync(url, new MoveCardRequest(board.List("Review").Id, 1, card.Version), Ct);
        board = await alice.Board(board.Id);
        Assert.Equal(["Choose an analytics tool", "Collect customer quotes"], board.Titles("Backlog"));
        Assert.Equal(["Accessibility audit", "Write the redirect map", "Contact form with spam filter"], board.Titles("Review"));
    }

    [Fact]
    public async Task Saving_a_card_stores_every_field()
    {
        var alice = await _app.SignedIn("alice");
        var board = await alice.SeededBoard();
        var card = board.Card("Write the redirect map");
        var done = board.List("Done");
        var label = board.Labels.Single(l => l.Name == "Marketing").Id;
        var update = new UpdateCardRequest(" New title ", "Text", new DateOnly(2027, 1, 5), done.Id,
            [label], [board.OwnerId], [new("One", true), new("Two", false)], card.Version);

        var response = await alice.PutAsJsonAsync($"/api/boards/{board.Id}/cards/{card.Id}", update, Ct);

        Assert.True(response.IsSuccessStatusCode);
        var saved = (await alice.Board(board.Id)).List("Done").Cards.Last();
        Assert.Equal(("New title", "Text", new DateOnly(2027, 1, 5)), (saved.Title, saved.Description, saved.DueDate));
        Assert.Equal([label], saved.LabelIds);
        Assert.Equal([board.OwnerId], saved.AssigneeIds);
        Assert.Equal([new("One", true), new("Two", false)], saved.Checklist);
    }

    [Fact]
    public async Task A_save_or_move_based_on_an_old_version_changes_nothing()
    {
        var alice = await _app.SignedIn("alice");
        var bob = await _app.SignedIn("bob");
        var board = await alice.SeededBoard();
        var card = board.Card("Write the redirect map");
        var backlog = board.List("Backlog").Id;
        var url = $"/api/boards/{board.Id}/cards/{card.Id}";
        await alice.PutAsJsonAsync(url, card.Edit(backlog) with { Title = "Alice was first" }, Ct);

        var save = await bob.PutAsJsonAsync(url, card.Edit(backlog) with { Title = "Bob was late" }, Ct);
        var move = await bob.PostAsJsonAsync($"{url}/move", new MoveCardRequest(board.List("Done").Id, 0, card.Version), Ct);
        var remove = await bob.DeleteAsync($"{url}?version={card.Version}", Ct);

        Assert.Equal(HttpStatusCode.Conflict, save.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, move.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, remove.StatusCode);
        Assert.Equal("Alice was first", (await alice.Board(board.Id)).List("Backlog").Cards[0].Title);
    }

    [Fact]
    public async Task Of_two_saves_at_the_same_time_only_one_wins()
    {
        var alice = await _app.SignedIn("alice");
        var bob = await _app.SignedIn("bob");
        var board = await alice.SeededBoard();
        var card = board.Card("Write the redirect map");
        var url = $"/api/boards/{board.Id}/cards/{card.Id}";
        var edit = card.Edit(board.List("Backlog").Id);

        var responses = await Task.WhenAll(
            alice.PutAsJsonAsync(url, edit with { Title = "A" }, Ct),
            bob.PutAsJsonAsync(url, edit with { Title = "B" }, Ct));

        Assert.Equal([HttpStatusCode.NoContent, HttpStatusCode.Conflict], responses.Select(r => r.StatusCode).Order());
    }

    [Fact]
    public async Task A_removed_card_can_be_restored()
    {
        var alice = await _app.SignedIn("alice");
        var board = await alice.SeededBoard();
        var card = board.Card("Choose an analytics tool");
        var url = $"/api/boards/{board.Id}/cards/{card.Id}";

        await alice.DeleteAsync($"{url}?version={card.Version}", Ct);
        Assert.Equal(["Write the redirect map", "Collect customer quotes"], (await alice.Board(board.Id)).Titles("Backlog"));

        await alice.PostAsync($"{url}/restore", null, Ct);
        Assert.Equal(["Write the redirect map", "Choose an analytics tool", "Collect customer quotes"], (await alice.Board(board.Id)).Titles("Backlog"));
    }

    [Fact]
    public async Task Lists_can_be_added_renamed_and_reordered()
    {
        var alice = await _app.SignedIn("alice");
        var board = await alice.SeededBoard();
        var url = $"/api/boards/{board.Id}/lists";

        await alice.PostAsJsonAsync(url, new NameRequest("Later"), Ct);
        await alice.PutAsJsonAsync($"{url}/{board.List("Backlog").Id}", new NameRequest("Ideas"), Ct);
        await alice.PostAsJsonAsync($"{url}/{board.List("Done").Id}/move", new MoveListRequest(0), Ct);

        Assert.Equal(["Done", "Ideas", "In progress", "Review", "Later"], (await alice.Board(board.Id)).Lists.Select(l => l.Name));
    }

    [Fact]
    public async Task Members_add_and_rename_labels_with_unique_names()
    {
        var bob = await _app.SignedIn("bob");
        var board = await bob.SeededBoard();
        var url = $"/api/boards/{board.Id}/labels";
        var content = board.Labels.Single(l => l.Name == "Content").Id;

        Assert.True((await bob.PostAsJsonAsync(url, new LabelRequest("Legal", LabelColour.Pink), Ct)).IsSuccessStatusCode);
        Assert.True((await bob.PutAsJsonAsync($"{url}/{content}", new LabelRequest("Copy", LabelColour.Purple), Ct)).IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await bob.PostAsJsonAsync(url, new LabelRequest("legal", LabelColour.Blue), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await bob.PostAsJsonAsync(url, new LabelRequest("Odd", (LabelColour)99), Ct)).StatusCode);

        Assert.Equal(["Copy", "Design", "Development", "Legal", "Marketing", "Research"], (await bob.Board(board.Id)).Labels.Select(l => l.Name));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task An_empty_name_is_refused(string name)
    {
        var alice = await _app.SignedIn("alice");

        var response = await alice.PostAsJsonAsync("/api/boards", new NameRequest(name), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_card_cannot_take_things_from_outside_its_board()
    {
        var alice = await _app.SignedIn("alice");
        var board = await alice.SeededBoard();
        var card = board.Card("Write the redirect map");
        var url = $"/api/boards/{board.Id}/cards/{card.Id}";
        var edit = card.Edit(board.List("Backlog").Id);

        HttpResponseMessage[] responses =
        [
            await alice.PutAsJsonAsync(url, edit with { LabelIds = [Guid.NewGuid()] }, Ct),
            await alice.PutAsJsonAsync(url, edit with { AssigneeIds = [Guid.NewGuid()] }, Ct),
            await alice.PutAsJsonAsync(url, edit with { ListId = Guid.NewGuid() }, Ct),
            await alice.PutAsJsonAsync(url, edit with { Title = new string('x', Limits.CardTitle + 1) }, Ct),
        ];

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode));
    }
}
