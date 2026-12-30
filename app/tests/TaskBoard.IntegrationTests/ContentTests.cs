using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

[Collection("app")]
public class ContentTests(AppFixture app)
{
    /// <summary>A new board of Alice with the lists "To do" and "Done" and the cards a, b, c in "To do".</summary>
    private async Task<(HttpClient Alice, string Url, Guid Board, Guid Todo, Guid Done, Guid A, Guid B, Guid C)> Given()
    {
        var alice = await app.SignIn("alice");
        var board = await alice.NewBoard();
        var url = $"api/boards/{board}";
        var todo = await alice.Create($"{url}/lists", new NameRequest("To do"));
        var done = await alice.Create($"{url}/lists", new NameRequest("Done"));
        var cards = new List<Guid>();
        foreach (var title in new[] { "a", "b", "c" })
            cards.Add(await alice.Create($"{url}/lists/{todo}/cards", new CreateCardRequest(title)));
        return (alice, url, board, todo, done, cards[0], cards[1], cards[2]);
    }

    private static IEnumerable<string> Titles(BoardDto board, Guid list) =>
        board.Lists.Single(l => l.Id == list).Cards.Select(c => c.Title);

    private static async Task<CardDto> Card(HttpClient client, Guid board, Guid card) =>
        (await client.Board(board)).Lists.SelectMany(l => l.Cards).Single(c => c.Id == card);

    private static UpdateCardRequest Edit(CardDto c) =>
        new(c.Version, c.Title, c.Description, c.DueDate, c.LabelIds, c.AssigneeIds, c.Checklist, null);

    [Fact]
    public async Task Lists_are_added_renamed_and_reordered()
    {
        var g = await Given();
        await g.Alice.PutAsJsonAsync($"{g.Url}/lists/{g.Todo}", new NameRequest(" Doing ")).Expect(HttpStatusCode.NoContent);
        await g.Alice.PostAsJsonAsync($"{g.Url}/lists/{g.Done}/move", new MoveListRequest(-1)).Expect(HttpStatusCode.NoContent);
        Assert.Equal(["Done", "Doing"], (await g.Alice.Board(g.Board)).Lists.Select(l => l.Name));

        // Moving past the end changes nothing.
        await g.Alice.PostAsJsonAsync($"{g.Url}/lists/{g.Done}/move", new MoveListRequest(-1)).Expect(HttpStatusCode.NoContent);
        Assert.Equal(["Done", "Doing"], (await g.Alice.Board(g.Board)).Lists.Select(l => l.Name));
    }

    [Fact]
    public async Task Cards_move_within_and_between_lists()
    {
        var g = await Given();
        await g.Alice.PostAsJsonAsync($"{g.Url}/cards/{g.C}/move", new MoveCardRequest(g.Todo, g.A)).Expect(HttpStatusCode.NoContent);
        Assert.Equal(["c", "a", "b"], Titles(await g.Alice.Board(g.Board), g.Todo));

        await g.Alice.PostAsJsonAsync($"{g.Url}/cards/{g.A}/move", new MoveCardRequest(g.Done, null)).Expect(HttpStatusCode.NoContent);
        await g.Alice.PostAsJsonAsync($"{g.Url}/cards/{g.B}/move", new MoveCardRequest(g.Done, g.A)).Expect(HttpStatusCode.NoContent);
        var board = await g.Alice.Board(g.Board);
        Assert.Equal(["c"], Titles(board, g.Todo));
        Assert.Equal(["b", "a"], Titles(board, g.Done));
    }

    [Fact]
    public async Task The_card_dialog_saves_every_field_at_once()
    {
        var g = await Given();
        var board = await g.Alice.Board(g.Board);
        var label = board.Labels[0].Id;
        var me = board.Members[0].UserId;
        var card = await Card(g.Alice, g.Board, g.A);
        var due = new DateOnly(2027, 3, 4);

        await g.Alice.PutAsJsonAsync($"{g.Url}/cards/{g.A}", new UpdateCardRequest(card.Version, " New title ",
            "Text", due, [label], [me], [new("one", true), new("two", false)], g.Done)).Expect(HttpStatusCode.NoContent);

        var saved = await Card(g.Alice, g.Board, g.A);
        Assert.Equal(("New title", "Text", (DateOnly?)due, g.Done),
            (saved.Title, saved.Description, saved.DueDate, saved.ListId));
        Assert.Equal([label], saved.LabelIds);
        Assert.Equal([me], saved.AssigneeIds);
        Assert.Equal([new("one", true), new("two", false)], saved.Checklist);
    }

    [Fact]
    public async Task A_refused_save_changes_nothing()
    {
        var g = await Given();
        var other = await Given();
        var card = await Card(g.Alice, g.Board, g.A);
        var foreignLabel = (await g.Alice.Board(other.Board)).Labels[0].Id;
        var carol = (await (await app.SignIn("carol")).Get<UserDto>("api/auth/me")).Id;
        var url = $"{g.Url}/cards/{g.A}";

        await g.Alice.PutAsJsonAsync(url, Edit(card) with { Title = "z", LabelIds = [foreignLabel] }).Expect(HttpStatusCode.BadRequest);
        await g.Alice.PutAsJsonAsync(url, Edit(card) with { Title = "z", AssigneeIds = [carol] }).Expect(HttpStatusCode.BadRequest);
        await g.Alice.PutAsJsonAsync(url, Edit(card) with { Title = " " }).Expect(HttpStatusCode.BadRequest);
        await g.Alice.PutAsJsonAsync(url, Edit(card) with { Title = new string('x', 201) }).Expect(HttpStatusCode.BadRequest);
        await g.Alice.PutAsJsonAsync(url, Edit(card) with { Title = "z", Checklist = [new(" ", false)] }).Expect(HttpStatusCode.BadRequest);
        await g.Alice.PutAsJsonAsync(url, Edit(card) with { Title = "z", ListId = other.Todo }).Expect(HttpStatusCode.NotFound);

        var after = await Card(g.Alice, g.Board, g.A);
        Assert.Equal(("a", 1, g.Todo), (after.Title, after.Version, after.ListId));
    }

    [Fact]
    public async Task A_save_based_on_old_content_is_refused_but_a_move_does_not_make_it_old()
    {
        var g = await Given();
        var opened = await Card(g.Alice, g.Board, g.A);
        await g.Alice.PostAsJsonAsync($"{g.Url}/cards/{g.A}/move", new MoveCardRequest(g.Done, null)).Expect(HttpStatusCode.NoContent);
        await g.Alice.PutAsJsonAsync($"{g.Url}/cards/{g.A}", Edit(opened) with { Title = "first" }).Expect(HttpStatusCode.NoContent);
        await g.Alice.PutAsJsonAsync($"{g.Url}/cards/{g.A}", Edit(opened) with { Title = "second" }).Expect(HttpStatusCode.Conflict);

        var after = await Card(g.Alice, g.Board, g.A);
        Assert.Equal(("first", g.Done), (after.Title, after.ListId));
    }

    [Fact]
    public async Task Removing_a_card_archives_it_and_it_can_be_restored()
    {
        var g = await Given();
        await g.Alice.PostAsync($"{g.Url}/cards/{g.A}/archive", null).Expect(HttpStatusCode.NoContent);
        Assert.Equal(["b", "c"], Titles(await g.Alice.Board(g.Board), g.Todo));
        var archived = Assert.Single(await g.Alice.Get<List<ArchivedCardDto>>($"{g.Url}/archived"));
        Assert.Equal(("a", "To do"), (archived.Title, archived.ListName));

        await g.Alice.PostAsync($"{g.Url}/cards/{g.A}/restore", null).Expect(HttpStatusCode.NoContent);
        Assert.Equal(["b", "c", "a"], Titles(await g.Alice.Board(g.Board), g.Todo));
        Assert.Empty(await g.Alice.Get<List<ArchivedCardDto>>($"{g.Url}/archived"));
    }

    [Fact]
    public async Task An_archived_card_cannot_be_saved_or_moved()
    {
        var g = await Given();
        var card = await Card(g.Alice, g.Board, g.A);
        await g.Alice.PostAsync($"{g.Url}/cards/{g.A}/archive", null).Expect(HttpStatusCode.NoContent);
        await g.Alice.PutAsJsonAsync($"{g.Url}/cards/{g.A}", Edit(card)).Expect(HttpStatusCode.Conflict);
        await g.Alice.PostAsJsonAsync($"{g.Url}/cards/{g.A}/move", new MoveCardRequest(g.Done, null)).Expect(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Members_add_and_rename_labels_with_distinct_names()
    {
        var g = await Given();
        var id = await g.Alice.Create($"{g.Url}/labels", new CreateLabelRequest("Urgent", LabelColour.Pink));
        await g.Alice.PostAsJsonAsync($"{g.Url}/labels", new CreateLabelRequest("urgent", LabelColour.Teal)).Expect(HttpStatusCode.Conflict);
        await g.Alice.PostAsJsonAsync($"{g.Url}/labels", new { name = "Odd", colour = 99 }).Expect(HttpStatusCode.BadRequest);
        await g.Alice.PutAsJsonAsync($"{g.Url}/labels/{id}", new NameRequest("design")).Expect(HttpStatusCode.Conflict);
        await g.Alice.PutAsJsonAsync($"{g.Url}/labels/{id}", new NameRequest("Soon")).Expect(HttpStatusCode.NoContent);

        var label = Assert.Single((await g.Alice.Board(g.Board)).Labels, l => l.Id == id);
        Assert.Equal(("Soon", LabelColour.Pink), (label.Name, label.Colour));
    }

    [Fact]
    public async Task A_member_edits_content_and_a_stranger_cannot()
    {
        var g = await Given();
        await g.Alice.Create($"{g.Url}/members", new AddMemberRequest("bob@example.test"));
        var bob = await app.SignIn("bob");
        await bob.Create($"{g.Url}/lists/{g.Todo}/cards", new CreateCardRequest("by bob"));

        var carol = await app.SignIn("carol");
        var card = await Card(g.Alice, g.Board, g.A);
        foreach (var call in new Func<Task<HttpResponseMessage>>[]
        {
            () => carol.PostAsJsonAsync($"{g.Url}/lists", new NameRequest("x")),
            () => carol.PutAsJsonAsync($"{g.Url}/lists/{g.Todo}", new NameRequest("x")),
            () => carol.PostAsJsonAsync($"{g.Url}/lists/{g.Todo}/move", new MoveListRequest(1)),
            () => carol.PostAsJsonAsync($"{g.Url}/lists/{g.Todo}/cards", new CreateCardRequest("x")),
            () => carol.PutAsJsonAsync($"{g.Url}/cards/{g.A}", Edit(card)),
            () => carol.PostAsJsonAsync($"{g.Url}/cards/{g.A}/move", new MoveCardRequest(g.Done, null)),
            () => carol.PostAsync($"{g.Url}/cards/{g.A}/archive", null),
            () => carol.PostAsync($"{g.Url}/cards/{g.A}/restore", null),
            () => carol.GetAsync($"{g.Url}/archived"),
            () => carol.PostAsJsonAsync($"{g.Url}/labels", new CreateLabelRequest("x", LabelColour.Teal)),
        })
            await call().Expect(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Ids_of_another_board_are_refused()
    {
        var mine = await Given();
        var other = await Given();
        await mine.Alice.PostAsync($"{mine.Url}/cards/{other.A}/archive", null).Expect(HttpStatusCode.NotFound);
        await mine.Alice.PostAsJsonAsync($"{mine.Url}/cards/{mine.A}/move", new MoveCardRequest(other.Todo, null)).Expect(HttpStatusCode.NotFound);
        await mine.Alice.PostAsJsonAsync($"{mine.Url}/lists/{other.Todo}/cards", new CreateCardRequest("x")).Expect(HttpStatusCode.NotFound);
        await mine.Alice.PutAsJsonAsync($"{mine.Url}/lists/{other.Todo}", new NameRequest("x")).Expect(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Changes_at_the_same_time_keep_every_card_once()
    {
        var g = await Given();
        var moves = new[] { g.A, g.B, g.C, g.A, g.B, g.C }.Select((card, i) =>
            g.Alice.PostAsJsonAsync($"{g.Url}/cards/{card}/move", new MoveCardRequest(i % 2 == 0 ? g.Done : g.Todo, null))
                .Expect(HttpStatusCode.NoContent));
        var adds = Enumerable.Range(0, 5).Select(i =>
            (Task)g.Alice.Create($"{g.Url}/lists/{g.Done}/cards", new CreateCardRequest($"n{i}")));
        await Task.WhenAll(moves.Concat(adds));

        var board = await g.Alice.Board(g.Board);
        Assert.Equal(8, board.Lists.SelectMany(l => l.Cards).Select(c => c.Id).Distinct().Count());
        Assert.Equal(8, board.Lists.Sum(l => l.Cards.Count));
    }
}
