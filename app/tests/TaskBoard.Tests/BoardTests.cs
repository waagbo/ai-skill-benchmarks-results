using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;
using TaskBoard.TestSupport;

namespace TaskBoard.Tests;

public class BoardTests(Postgres postgres) : ApiTest(postgres)
{
    [Fact]
    public async Task A_new_database_holds_the_data_of_the_task()
    {
        var board = await BoardAsync(await SignInAsync("alice"));
        var today = DateOnly.FromDateTime(DateTime.Now);
        string People(CardDto c) => string.Join(",", board.Members.Where(m => c.AssigneeIds.Contains(m.Id)).Select(m => m.Name.Split(' ')[0]));
        string Labels(CardDto c) => string.Join(",", board.Labels.Where(l => c.LabelIds.Contains(l.Id)).Select(l => l.Name));
        var rows = board.Lists.SelectMany(l => l.Cards.Select(c =>
            $"{l.Name}|{c.Title}|{Labels(c)}|{(c.DueDate is { } d ? (d.DayNumber - today.DayNumber).ToString() : "")}|"
            + $"{(c.Checklist.Count > 0 ? $"{c.Checklist.Count(i => i.Done)} of {c.Checklist.Count}" : "")}|{People(c)}"));

        Assert.Equal("Website relaunch", board.Name);
        Assert.Equal(
        [
            "Backlog|Write the redirect map|Content|||",
            "Backlog|Choose an analytics tool|Research|14||Bob",
            "Backlog|Collect customer quotes|Content,Marketing||0 of 4|",
            "In progress|Design the pricing page|Design|2|3 of 5|Alice",
            "In progress|Move the blog to the new CMS|Content,Development|-1|6 of 9|Alice,Bob",
            "Review|Accessibility audit|Design,Research|1|4 of 4|Bob",
            "Review|Contact form with spam filter|Development|||Alice",
            "Done|Set up the staging environment|Development||3 of 3|Bob",
        ], rows);
    }

    [Fact]
    public async Task A_new_board_belongs_to_the_one_who_made_it()
    {
        var carol = await SignInAsync("carol");
        await AssertStatusAsync(HttpStatusCode.BadRequest, carol.PostAsJsonAsync("/api/boards", new CreateBoardRequest("  ")));
        await AssertStatusAsync(HttpStatusCode.Created, carol.PostAsJsonAsync("/api/boards", new CreateBoardRequest(" Garden ")));

        var board = await BoardAsync(carol);
        Assert.Equal("Garden", board.Name);
        Assert.Equal(board.OwnerId, Assert.Single(board.Members).Id);
        Assert.Empty(board.Lists);
    }

    [Fact]
    public async Task Lists_are_added_at_the_end_renamed_and_reordered()
    {
        var alice = await SignInAsync("alice");
        var board = await BoardAsync(alice);
        var url = $"/api/boards/{board.Id}/lists";

        await AssertStatusAsync(HttpStatusCode.NoContent, alice.PostAsJsonAsync(url, new ListNameRequest("Later")));
        await AssertStatusAsync(HttpStatusCode.NoContent, alice.PutAsJsonAsync($"{url}/{List(board, "Done").Id}", new ListNameRequest("Shipped")));
        await AssertStatusAsync(HttpStatusCode.NoContent, alice.PostAsJsonAsync($"{url}/{List(board, "Review").Id}/move", new MoveListRequest(0)));
        await AssertStatusAsync(HttpStatusCode.BadRequest, alice.PostAsJsonAsync(url, new ListNameRequest(new string('x', Limits.ListName + 1))));

        Assert.Equal(["Review", "Backlog", "In progress", "Shipped", "Later"], (await BoardAsync(alice)).Lists.Select(l => l.Name));
    }

    [Fact]
    public async Task A_card_is_added_at_the_end_and_saves_every_field()
    {
        var alice = await SignInAsync("alice");
        var board = await BoardAsync(alice);
        var url = $"/api/boards/{board.Id}";
        await AssertStatusAsync(HttpStatusCode.NoContent,
            alice.PostAsJsonAsync($"{url}/lists/{List(board, "Done").Id}/cards", new CreateCardRequest("Announce it")));
        board = await BoardAsync(alice);
        var card = Card(board, "Announce it");
        Assert.Equal(["Set up the staging environment", "Announce it"], Titles(board, "Done"));

        var request = new SaveCardRequest(card.Version, "Announce it widely", "By mail.", List(board, "Review").Id, 1,
            new DateOnly(2027, 3, 4), [board.Labels[0].Id], [board.Members[1].Id],
            [new("Write", true), new("Send", false)]);
        await AssertStatusAsync(HttpStatusCode.NoContent, alice.PutAsJsonAsync($"{url}/cards/{card.Id}", request));

        board = await BoardAsync(alice);
        var saved = Card(board, "Announce it widely");
        Assert.Equal("By mail.", saved.Description);
        Assert.Equal(new DateOnly(2027, 3, 4), saved.DueDate);
        Assert.Equal(request.LabelIds, saved.LabelIds);
        Assert.Equal(request.AssigneeIds, saved.AssigneeIds);
        Assert.Equal(request.Checklist, saved.Checklist);
        Assert.Equal(["Accessibility audit", "Announce it widely", "Contact form with spam filter"], Titles(board, "Review"));

        // Saving again with the same labels and people keeps them, and empties what was emptied.
        await AssertStatusAsync(HttpStatusCode.NoContent,
            alice.PutAsJsonAsync($"{url}/cards/{card.Id}", Unchanged(board, saved) with { DueDate = null, Checklist = [] }));
        saved = Card(await BoardAsync(alice), "Announce it widely");
        Assert.Equal(request.LabelIds, saved.LabelIds);
        Assert.Equal(request.AssigneeIds, saved.AssigneeIds);
        Assert.Null(saved.DueDate);
        Assert.Empty(saved.Checklist);
    }

    [Fact]
    public async Task A_save_with_a_label_or_person_from_elsewhere_changes_nothing()
    {
        var alice = await SignInAsync("alice");
        var board = await BoardAsync(alice);
        var card = Card(board, "Write the redirect map");
        var url = $"/api/boards/{board.Id}/cards/{card.Id}";
        var request = Unchanged(board, card) with { Title = "Changed", ListId = List(board, "Done").Id };

        await AssertStatusAsync(HttpStatusCode.BadRequest, alice.PutAsJsonAsync(url, request with { LabelIds = [Guid.NewGuid()] }));
        await AssertStatusAsync(HttpStatusCode.BadRequest, alice.PutAsJsonAsync(url, request with { AssigneeIds = [Guid.NewGuid()] }));
        await AssertStatusAsync(HttpStatusCode.BadRequest, alice.PutAsJsonAsync(url, request with { ListId = Guid.NewGuid() }));
        await AssertStatusAsync(HttpStatusCode.BadRequest, alice.PutAsJsonAsync(url, request with { Title = " " }));
        await AssertStatusAsync(HttpStatusCode.BadRequest, alice.PutAsJsonAsync(url, request with { Checklist = [new(" ", false)] }));

        Assert.Equal(card.Title, Card(await BoardAsync(alice), card.Title).Title);
        Assert.Contains(card.Title, Titles(await BoardAsync(alice), "Backlog"));
    }

    [Fact]
    public async Task Cards_move_within_a_list_and_between_lists()
    {
        var alice = await SignInAsync("alice");
        var board = await BoardAsync(alice);
        var url = $"/api/boards/{board.Id}/cards";
        var last = Card(board, "Collect customer quotes");

        await AssertStatusAsync(HttpStatusCode.NoContent, alice.PostAsJsonAsync($"{url}/{last.Id}/move",
            new MoveCardRequest(last.Version, List(board, "Backlog").Id, Card(board, "Write the redirect map").Id)));
        board = await BoardAsync(alice);
        Assert.Equal(["Collect customer quotes", "Write the redirect map", "Choose an analytics tool"], Titles(board, "Backlog"));

        last = Card(board, "Collect customer quotes");
        await AssertStatusAsync(HttpStatusCode.NoContent, alice.PostAsJsonAsync($"{url}/{last.Id}/move",
            new MoveCardRequest(last.Version, List(board, "Done").Id, null)));
        board = await BoardAsync(alice);
        Assert.Equal(["Write the redirect map", "Choose an analytics tool"], Titles(board, "Backlog"));
        Assert.Equal(["Set up the staging environment", "Collect customer quotes"], Titles(board, "Done"));
    }

    [Fact]
    public async Task A_change_to_a_card_that_someone_else_changed_is_refused()
    {
        var alice = await SignInAsync("alice");
        var bob = await SignInAsync("bob");
        var board = await BoardAsync(alice);
        var card = Card(board, "Write the redirect map");
        var url = $"/api/boards/{board.Id}/cards/{card.Id}";

        await AssertStatusAsync(HttpStatusCode.NoContent, bob.PutAsJsonAsync(url, Unchanged(board, card) with { Title = "Bob's title" }));

        await AssertStatusAsync(HttpStatusCode.Conflict, alice.PutAsJsonAsync(url, Unchanged(board, card) with { Title = "Alice's title" }));
        await AssertStatusAsync(HttpStatusCode.Conflict,
            alice.PostAsJsonAsync($"{url}/move", new MoveCardRequest(card.Version, List(board, "Done").Id, null)));
        await AssertStatusAsync(HttpStatusCode.Conflict, alice.DeleteAsync($"{url}?version={card.Version}"));
        Assert.Contains("Bob's title", Titles(await BoardAsync(alice), "Backlog"));
    }

    [Fact]
    public async Task Of_saves_that_arrive_together_exactly_one_wins()
    {
        var alice = await SignInAsync("alice");
        var board = await BoardAsync(alice);
        var card = Card(board, "Write the redirect map");
        var url = $"/api/boards/{board.Id}/cards/{card.Id}";

        var answers = await Task.WhenAll(Enumerable.Range(0, 8).Select(i =>
            alice.PutAsJsonAsync(url, Unchanged(board, card) with { Title = $"Title {i}" })));

        Assert.Single(answers, a => a.StatusCode == HttpStatusCode.NoContent);
        Assert.Equal(7, answers.Count(a => a.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Cards_added_together_each_get_their_own_place()
    {
        var alice = await SignInAsync("alice");
        var board = await BoardAsync(alice);
        var url = $"/api/boards/{board.Id}/lists/{List(board, "Done").Id}/cards";

        await Task.WhenAll(Enumerable.Range(0, 8).Select(i => alice.PostAsJsonAsync(url, new CreateCardRequest($"Card {i}"))));
        board = await BoardAsync(alice);
        var added = List(board, "Done").Cards[^1];
        await AssertStatusAsync(HttpStatusCode.NoContent, alice.PostAsJsonAsync($"/api/boards/{board.Id}/cards/{added.Id}/move",
            new MoveCardRequest(added.Version, List(board, "Done").Id, List(board, "Done").Cards[0].Id)));

        var titles = Titles(await BoardAsync(alice), "Done");
        Assert.Equal(9, titles.Length);
        Assert.Equal(added.Title, titles[0]);
    }

    [Fact]
    public async Task A_removed_card_is_gone()
    {
        var alice = await SignInAsync("alice");
        var board = await BoardAsync(alice);
        var card = Card(board, "Write the redirect map");

        await AssertStatusAsync(HttpStatusCode.NoContent, alice.DeleteAsync($"/api/boards/{board.Id}/cards/{card.Id}?version={card.Version}"));

        Assert.Equal(["Choose an analytics tool", "Collect customer quotes"], Titles(await BoardAsync(alice), "Backlog"));
    }

    [Fact]
    public async Task Members_add_and_rename_labels_with_names_unique_on_the_board()
    {
        var bob = await SignInAsync("bob");
        var board = await BoardAsync(bob);
        var url = $"/api/boards/{board.Id}/labels";

        await AssertStatusAsync(HttpStatusCode.OK, bob.PostAsJsonAsync(url, new LabelRequest("Urgent", LabelColor.Pink)));
        await AssertStatusAsync(HttpStatusCode.BadRequest, bob.PostAsJsonAsync(url, new LabelRequest("urgent", LabelColor.Blue)));
        await AssertStatusAsync(HttpStatusCode.BadRequest, bob.PostAsJsonAsync(url, new LabelRequest("Odd", (LabelColor)99)));
        await AssertStatusAsync(HttpStatusCode.NoContent,
            bob.PutAsJsonAsync($"{url}/{board.Labels.Single(l => l.Name == "Design").Id}", new LabelRequest("UX", LabelColor.Teal)));

        var labels = (await BoardAsync(bob)).Labels;
        Assert.Equal(["Content", "Development", "Marketing", "Research", "Urgent", "UX"], labels.Select(l => l.Name));
        Assert.Equal(LabelColor.Teal, labels.Single(l => l.Name == "UX").Color);
    }

    [Fact]
    public async Task When_the_database_fails_the_server_says_so_and_recovers()
    {
        var alice = await SignInAsync("alice");
        var board = await BoardAsync(alice);
        try
        {
            await Postgres.ExecuteAsync($"ALTER DATABASE {App.Database} ALLOW_CONNECTIONS false");
            await Postgres.ExecuteAsync($"SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = '{App.Database}'");

            await AssertStatusAsync(HttpStatusCode.ServiceUnavailable,
                alice.PostAsJsonAsync($"/api/boards/{board.Id}/lists", new ListNameRequest("Lost")));
        }
        finally
        {
            await Postgres.ExecuteAsync($"ALTER DATABASE {App.Database} ALLOW_CONNECTIONS true");
        }

        Assert.DoesNotContain((await BoardAsync(alice)).Lists, l => l.Name == "Lost");
    }
}
