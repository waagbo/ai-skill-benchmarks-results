using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;

namespace TaskBoard.Server.Tests;

public class CardTests(ServerFixture server)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<TestBoard> BoardWithCards()
    {
        var board = await TestBoard.Create(server, "Backlog", "Done");
        foreach (var title in new[] { "a", "b", "c" })
        {
            await board.AddCard("Backlog", title);
        }

        return board;
    }

    private static async Task<Guid> CardId(TestBoard board, string title) =>
        (await board.Read()).Lists.SelectMany(l => l.Cards).Single(c => c.Title == title).Id;

    [Theory]
    [InlineData("a", "Backlog", "c", "Backlog: b, c, a | Done:")]
    [InlineData("c", "Backlog", "a", "Backlog: c, a, b | Done:")]
    [InlineData("b", "Done", null, "Backlog: a, c | Done: b")]
    [InlineData("a", "Backlog", null, "Backlog: b, c, a | Done:")]
    [InlineData("b", "Backlog", "b", "Backlog: a, b, c | Done:")]
    public async Task Cards_move_within_and_between_lists(string card, string list, string? onto, string layout)
    {
        var board = await BoardWithCards();
        Guid? onCardId = onto is null ? null : await CardId(board, onto);

        TestBoard.AssertStatus(HttpStatusCode.NoContent, await board.Move(await CardId(board, card), list, onCardId));

        Assert.Equal(layout, await board.Layout());
    }

    [Fact]
    public async Task A_card_takes_the_place_of_the_target_where_the_target_is_now()
    {
        var board = await BoardWithCards();
        var (a, c) = (await CardId(board, "a"), await CardId(board, "c"));
        var d = await board.AddCard("Done", "d");
        // Someone else moves the target after the sender has read the board.
        await board.Move(c, "Backlog", a);

        TestBoard.AssertStatus(HttpStatusCode.NoContent, await board.Move(d, "Backlog", c));

        Assert.Equal("Backlog: d, c, a, b | Done:", await board.Layout());
    }

    [Fact]
    public async Task A_move_onto_a_card_that_has_left_the_list_changes_nothing()
    {
        var board = await BoardWithCards();
        var (a, c) = (await CardId(board, "a"), await CardId(board, "c"));
        await board.Move(c, "Done", null);

        TestBoard.AssertStatus(HttpStatusCode.Conflict, await board.Move(a, "Backlog", c));

        Assert.Equal("Backlog: a, b | Done: c", await board.Layout());
    }

    [Fact]
    public async Task Moves_made_at_the_same_time_leave_the_positions_whole()
    {
        var board = await TestBoard.Create(server, "Backlog", "Done");
        var cards = new List<Guid>();
        for (var i = 0; i < 30; i++)
        {
            cards.Add(await board.AddCard("Backlog", $"card {i}"));
        }

        // Each move takes a card out of one list and puts it at the end of the other.
        Guid[] lists = [await board.ListId("Backlog"), await board.ListId("Done")];
        var responses = await Task.WhenAll(cards.Select((card, i) => board.Owner.PostAsJsonAsync(
            $"{board.Url}/cards/{card}/move", new MoveCardRequest(lists[1], null), Ct))
            .Concat(cards.Take(15).Select(card => board.Owner.PostAsJsonAsync(
                $"{board.Url}/cards/{card}/move", new MoveCardRequest(lists[0], null), Ct))));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.NoContent, r.StatusCode));
        var positions = await server.WithDatabase(db => db.Cards
            .Where(c => c.List.BoardId == board.Id)
            .Select(c => new { c.ListId, c.Position })
            .ToListAsync(Ct));
        Assert.Equal(30, positions.Count);
        foreach (var list in positions.GroupBy(p => p.ListId))
        {
            Assert.Equal(Enumerable.Range(0, list.Count()), list.Select(p => p.Position).Order());
        }
    }

    [Fact]
    public async Task Lists_are_added_at_the_end_renamed_and_reordered()
    {
        var board = await TestBoard.Create(server, "One", "Two", "Three");

        TestBoard.AssertStatus(HttpStatusCode.NoContent, await board.Owner.PostAsJsonAsync(
            $"{board.Url}/lists/{await board.ListId("Three")}/move", new MoveListRequest(0), Ct));
        TestBoard.AssertStatus(HttpStatusCode.NoContent, await board.Owner.PutAsJsonAsync(
            $"{board.Url}/lists/{await board.ListId("One")}", new RenameListRequest("  First  "), Ct));

        Assert.Equal(["Three", "First", "Two"], (await board.Read()).Lists.Select(l => l.Name));
    }

    [Fact]
    public async Task An_update_saves_every_field()
    {
        var board = await BoardWithCards();
        var bob = await board.AddMember("bob");
        var design = await board.AddLabel("Design", LabelColor.Peach);
        var content = await board.AddLabel("Content", LabelColor.Lavender);
        var card = await board.Card(await CardId(board, "a"));

        TestBoard.AssertStatus(HttpStatusCode.NoContent, await board.Update(card.Id, new UpdateCardRequest(
            "New title",
            "Line one\nLine two",
            new DateOnly(2027, 2, 3),
            [design.Id, content.Id],
            [bob.Id],
            [new(null, "first", true), new(null, "second", false)],
            await board.ListId("Done"),
            card.Version)));

        var saved = await board.Card(card.Id);
        Assert.Equal("New title", saved.Title);
        Assert.Equal("Line one\nLine two", saved.Description);
        Assert.Equal(new DateOnly(2027, 2, 3), saved.DueDate);
        Assert.Equal([design.Id, content.Id], saved.LabelIds);
        Assert.Equal([bob.Id], saved.AssigneeIds);
        Assert.Equal(["first", "second"], saved.Checklist.Select(i => i.Text));
        Assert.Equal("Backlog: b, c | Done: New title", await board.Layout());
        var summary = (await board.Read()).Lists[1].Cards.Single();
        Assert.Equal((1, 2), (summary.ChecklistDone, summary.ChecklistTotal));
    }

    [Fact]
    public async Task An_edit_of_an_old_version_is_refused()
    {
        var board = await BoardWithCards();
        var card = await board.Card(await CardId(board, "a"));
        TestBoard.AssertStatus(HttpStatusCode.NoContent,
            await board.Update(card.Id, TestBoard.Unchanged(card) with { Title = "Saved first" }));

        var response = await board.Update(card.Id, TestBoard.Unchanged(card) with { Title = "Saved second" });

        TestBoard.AssertStatus(HttpStatusCode.Conflict, response);
        Assert.Equal("Saved first", (await board.Card(card.Id)).Title);
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData("ok", "too long")]
    public async Task Invalid_text_changes_nothing(string title, string descriptionCase)
    {
        var board = await BoardWithCards();
        var card = await board.Card(await CardId(board, "a"));
        var description = descriptionCase == "too long" ? new string('x', Limits.Description + 1) : "changed";

        var response = await board.Update(card.Id, TestBoard.Unchanged(card) with
        {
            Title = title,
            Description = description,
            MoveToListId = await board.ListId("Done"),
        });

        TestBoard.AssertStatus(HttpStatusCode.BadRequest, response);
        Assert.Equal("Backlog: a, b, c | Done:", await board.Layout());
    }

    [Fact]
    public async Task A_request_with_a_missing_field_is_a_bad_request()
    {
        var board = await BoardWithCards();

        var response = await board.Owner.PostAsJsonAsync($"{board.Url}/lists", new { }, Ct);

        TestBoard.AssertStatus(HttpStatusCode.BadRequest, response);
    }

    [Fact]
    public async Task An_empty_checklist_item_is_a_bad_request()
    {
        var board = await BoardWithCards();
        var card = await board.Card(await CardId(board, "a"));

        var response = await board.Update(card.Id, TestBoard.Unchanged(card) with { Checklist = [null!] });

        TestBoard.AssertStatus(HttpStatusCode.BadRequest, response);
    }

    [Fact]
    public async Task A_removed_checklist_item_stays_in_the_database()
    {
        var board = await BoardWithCards();
        var card = await board.Card(await CardId(board, "a"));
        await board.Update(card.Id, TestBoard.Unchanged(card) with { Checklist = [new(null, "keep", false), new(null, "drop", true)] });
        card = await board.Card(card.Id);

        await board.Update(card.Id, TestBoard.Unchanged(card) with { Checklist = [card.Checklist[0]] });

        Assert.Equal(["keep"], (await board.Card(card.Id)).Checklist.Select(i => i.Text));
        var rows = await server.WithDatabase(db => db.ChecklistItems.Where(i => i.CardId == card.Id).ToListAsync(Ct));
        Assert.Equal(2, rows.Count);
        Assert.NotNull(rows.Single(i => i.Text == "drop").RemovedAt);
    }

    [Fact]
    public async Task A_removed_card_is_archived_and_comes_back_to_its_place()
    {
        var board = await BoardWithCards();
        var b = await CardId(board, "b");

        TestBoard.AssertStatus(HttpStatusCode.NoContent, await board.Owner.DeleteAsync($"{board.Url}/cards/{b}", Ct));

        Assert.Equal("Backlog: a, c | Done:", await board.Layout());
        TestBoard.AssertStatus(HttpStatusCode.NotFound, await board.Owner.GetAsync($"{board.Url}/cards/{b}", Ct));
        var archived = await TestBoard.Body<List<ArchivedCardDto>>(await board.Owner.GetAsync($"{board.Url}/archived-cards", Ct));
        Assert.Equal(("b", "Backlog"), (archived.Single().Title, archived.Single().ListName));

        TestBoard.AssertStatus(HttpStatusCode.NoContent, await board.Owner.PostAsync($"{board.Url}/cards/{b}/restore", null, Ct));

        Assert.Equal("Backlog: a, b, c | Done:", await board.Layout());
    }

    [Fact]
    public async Task Two_labels_of_a_board_cannot_differ_in_colour_only()
    {
        var board = await TestBoard.Create(server);
        await board.AddLabel("Design", LabelColor.Peach);
        var other = await board.AddLabel("Content", LabelColor.Blue);

        TestBoard.AssertStatus(HttpStatusCode.BadRequest, await board.Owner.PostAsJsonAsync(
            $"{board.Url}/labels", new CreateLabelRequest("design", LabelColor.Teal), Ct));
        TestBoard.AssertStatus(HttpStatusCode.BadRequest, await board.Owner.PutAsJsonAsync(
            $"{board.Url}/labels/{other.Id}", new RenameLabelRequest("DESIGN"), Ct));
        TestBoard.AssertStatus(HttpStatusCode.BadRequest, await board.Owner.PostAsJsonAsync(
            $"{board.Url}/labels", new { name = "Custom", color = 42 }, Ct));
    }
}
