using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

/// <summary>Lists, cards, labels and members.</summary>
public sealed class BoardTests(AppFixture fixture)
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    private async Task<(HttpClient Client, TestBoard Board)> NewBoardAsync()
    {
        var client = await fixture.AliceAsync();
        return (client, await TestBoard.CreateAsync(client));
    }

    [Fact]
    public async Task Lists_are_added_at_the_end_renamed_and_reordered()
    {
        var (client, board) = await NewBoardAsync();
        var first = await board.AddListAsync("One");
        await board.AddListAsync("Two");
        var third = await board.AddListAsync("Three");

        await client.PutAsJsonAsync($"{board.Url}/lists/{first}", new NameRequest("  First  "), Cancel);
        await client.PutAsJsonAsync($"{board.Url}/lists/{third}/position", new MoveListRequest(0), Cancel);

        Assert.Equal(["Three", "First", "Two"], (await board.ReadAsync()).Lists.Select(l => l.Name));
    }

    [Fact]
    public async Task Cards_move_within_a_list_and_between_lists()
    {
        var (_, board) = await NewBoardAsync();
        var todo = await board.AddListAsync("To do");
        var done = await board.AddListAsync("Done");
        var a = await board.AddCardAsync(todo, "a");
        var b = await board.AddCardAsync(todo, "b");
        var c = await board.AddCardAsync(todo, "c");

        await board.MoveCardAsync(c, todo, beforeCardId: a);
        Assert.Equal("To do: c, a, b | Done:", await board.LayoutAsync());

        await board.MoveCardAsync(c, todo);
        Assert.Equal("To do: a, b, c | Done:", await board.LayoutAsync());

        await board.MoveCardAsync(b, done);
        await board.MoveCardAsync(a, done, beforeCardId: b);
        Assert.Equal("To do: c | Done: a, b", await board.LayoutAsync());

        // Positions stay 0, 1, 2 in every list, so the next card lands at the end.
        await board.AddCardAsync(todo, "d");
        var positions = await fixture.QueryAsync(db => db.Cards
            .Where(card => card.List.BoardId == board.Id)
            .OrderBy(card => card.List.Position).ThenBy(card => card.Position)
            .Select(card => card.Position)
            .ToListAsync(Cancel));
        Assert.Equal([0, 1, 0, 1], positions);
    }

    [Fact]
    public async Task A_move_next_to_a_card_that_has_left_the_list_is_refused()
    {
        var (_, board) = await NewBoardAsync();
        var todo = await board.AddListAsync("To do");
        var done = await board.AddListAsync("Done");
        var a = await board.AddCardAsync(todo, "a");
        var b = await board.AddCardAsync(done, "b");

        var response = await board.MoveCardAsync(a, todo, beforeCardId: b);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("To do: a | Done: b", await board.LayoutAsync());
    }

    [Fact]
    public async Task Cards_added_and_moved_at_the_same_time_get_their_own_positions()
    {
        var (_, board) = await NewBoardAsync();
        var list = await board.AddListAsync("Busy");

        var ids = await Task.WhenAll(Enumerable.Range(0, 12).Select(i => board.AddCardAsync(list, $"card {i}")));
        var moves = await Task.WhenAll(ids.Take(6).Select(id => board.MoveCardAsync(id, list, beforeCardId: ids[^1])));

        Assert.All(moves, response => Assert.Equal(HttpStatusCode.NoContent, response.StatusCode));
        var positions = await fixture.QueryAsync(db => db.Cards.Where(c => c.ListId == list).Select(c => c.Position).Order().ToListAsync(Cancel));
        Assert.Equal(Enumerable.Range(0, 12), positions);
    }

    [Fact]
    public async Task Saving_a_card_stores_every_field()
    {
        var (client, board) = await NewBoardAsync();
        await board.AddMemberAsync("bob@example.test");
        var todo = await board.AddListAsync("To do");
        var done = await board.AddListAsync("Done");
        var cardId = await board.AddCardAsync(todo, "Old title");
        var urgent = await board.AddLabelAsync("Urgent", LabelColour.Pink);
        var later = await board.AddLabelAsync("Later", LabelColour.Teal);
        var bob = (await board.ReadAsync()).Members.Single(m => m.Email == "bob@example.test").UserId;
        var card = await board.ReadCardAsync(cardId);

        var response = await board.UpdateCardAsync(cardId, new UpdateCardRequest(
            " New title ", "Line one\nLine two", new DateOnly(2027, 3, 4), [urgent, later], [bob],
            [new("first", true), new("second", false)], MoveToListId: done, card.Version));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var saved = await board.ReadCardAsync(cardId);
        Assert.Equal("New title", saved.Title);
        Assert.Equal("Line one\nLine two", saved.Description);
        Assert.Equal(new DateOnly(2027, 3, 4), saved.DueDate);
        Assert.Equal([urgent, later], saved.LabelIds);
        Assert.Equal([bob], saved.AssigneeIds);
        Assert.Equal([new ChecklistItemDto("first", true), new ChecklistItemDto("second", false)], saved.Checklist);
        Assert.Equal(done, saved.ListId);

        // A second save keeps the labels in the new order and removes what was taken away.
        await board.UpdateCardAsync(cardId, TestBoard.Unchanged(saved) with
        {
            LabelIds = [later, urgent],
            AssigneeIds = [],
            Checklist = [new("second", true)],
            DueDate = null,
        });
        var again = await board.ReadCardAsync(cardId);
        Assert.Equal([later, urgent], again.LabelIds);
        Assert.Empty(again.AssigneeIds);
        Assert.Equal([new ChecklistItemDto("second", true)], again.Checklist);
        Assert.Null(again.DueDate);
    }

    [Fact]
    public async Task A_save_over_someone_elses_change_is_refused_but_a_move_is_not_a_change()
    {
        var (_, board) = await NewBoardAsync();
        var todo = await board.AddListAsync("To do");
        var done = await board.AddListAsync("Done");
        var cardId = await board.AddCardAsync(todo, "Card");
        var opened = await board.ReadCardAsync(cardId);

        // Someone moves the card while the dialog is open: the save still works and leaves the card where it is.
        await board.MoveCardAsync(cardId, done);
        var first = await board.UpdateCardAsync(cardId, TestBoard.Unchanged(opened) with { Title = "First save" });
        var second = await board.UpdateCardAsync(cardId, TestBoard.Unchanged(opened) with { Title = "Stale save" });

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal("To do: | Done: First save", await board.LayoutAsync());
    }

    [Fact]
    public async Task Removing_a_card_closes_the_gap()
    {
        var (client, board) = await NewBoardAsync();
        var list = await board.AddListAsync("To do");
        var a = await board.AddCardAsync(list, "a");
        await board.AddCardAsync(list, "b");

        var response = await client.DeleteAsync($"{board.Url}/cards/{a}", Cancel);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("To do: b", await board.LayoutAsync());
        Assert.Equal(0, await fixture.QueryAsync(db => db.Cards.Where(c => c.ListId == list).Select(c => c.Position).SingleAsync(Cancel)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("too long")]
    [InlineData("null character")]
    public async Task Names_and_titles_must_be_present_and_short_enough(string kind)
    {
        var (client, board) = await NewBoardAsync();
        var list = await board.AddListAsync("To do");
        var text = kind switch
        {
            "too long" => new string('x', 201),
            "null character" => "a\0b",
            _ => kind,
        };

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/boards", new NameRequest(text), Cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"{board.Url}/lists", new NameRequest(text), Cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"{board.Url}/lists/{list}/cards", new CreateCardRequest(text), Cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"{board.Url}/labels", new CreateLabelRequest(text, LabelColour.Blue), Cancel)).StatusCode);
    }

    [Fact]
    public async Task A_description_or_checklist_that_is_too_large_is_refused()
    {
        var (_, board) = await NewBoardAsync();
        var cardId = await board.AddCardAsync(await board.AddListAsync("To do"), "Card");
        var card = TestBoard.Unchanged(await board.ReadCardAsync(cardId));

        var description = await board.UpdateCardAsync(cardId, card with { Description = new string('x', Limits.Description + 1) });
        var items = await board.UpdateCardAsync(cardId, card with { Checklist = [.. Enumerable.Repeat(new ChecklistItemDto("x", false), Limits.ChecklistItems + 1)] });
        var blank = await board.UpdateCardAsync(cardId, card with { Checklist = [new(" ", false)] });

        Assert.Equal(HttpStatusCode.BadRequest, description.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, items.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);
    }

    [Fact]
    public async Task Labels_belong_to_one_board_and_their_names_differ()
    {
        var (client, board) = await NewBoardAsync();
        var urgent = await board.AddLabelAsync("Urgent");
        var other = await board.AddLabelAsync("Other");

        var duplicate = await client.PostAsJsonAsync($"{board.Url}/labels", new CreateLabelRequest("URGENT", LabelColour.Pink), Cancel);
        var renameToTaken = await client.PutAsJsonAsync($"{board.Url}/labels/{other}", new NameRequest("urgent"), Cancel);
        var ownNewCasing = await client.PutAsJsonAsync($"{board.Url}/labels/{urgent}", new NameRequest("URGENT"), Cancel);
        var unknownColour = await client.PostAsJsonAsync($"{board.Url}/labels", new { name = "Odd", colour = 42 }, Cancel);

        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, renameToTaken.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, ownNewCasing.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, unknownColour.StatusCode);
        Assert.Equal(["Other", "URGENT"], (await board.ReadAsync()).Labels.Select(l => l.Name));

        // Another board may use the same name.
        await (await TestBoard.CreateAsync(client)).AddLabelAsync("Urgent");
    }

    [Fact]
    public async Task A_board_holds_a_limited_number_of_lists_labels_and_cards()
    {
        var (client, board) = await NewBoardAsync();
        var list = await board.AddListAsync("To do");
        for (var i = 1; i < Limits.ListsPerBoard; i++)
        {
            await board.AddListAsync($"List {i}");
        }

        for (var i = 0; i < Limits.LabelsPerBoard; i++)
        {
            await board.AddLabelAsync($"Label {i}");
        }

        // All cards but one go straight into the database, which is far quicker.
        await fixture.QueryAsync(db =>
        {
            db.Cards.AddRange(Enumerable.Range(0, Limits.CardsPerBoard - 1).Select(i =>
                new Card { Id = Guid.CreateVersion7(), ListId = list, Title = $"Card {i}", Position = i }));
            return db.SaveChangesAsync(Cancel);
        });
        await board.AddCardAsync(list, "The last one");

        var oneList = await client.PostAsJsonAsync($"{board.Url}/lists", new NameRequest("Too many"), Cancel);
        var oneLabel = await client.PostAsJsonAsync($"{board.Url}/labels", new CreateLabelRequest("Too many", LabelColour.Blue), Cancel);
        var oneCard = await client.PostAsJsonAsync($"{board.Url}/lists/{list}/cards", new CreateCardRequest("Too many"), Cancel);

        Assert.Equal(HttpStatusCode.BadRequest, oneList.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, oneLabel.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, oneCard.StatusCode);
    }

    [Fact]
    public async Task The_owner_adds_an_existing_user_by_email()
    {
        var (client, board) = await NewBoardAsync();

        await board.AddMemberAsync("  CAROL@example.test ");
        var again = await client.PostAsJsonAsync($"{board.Url}/members", new AddMemberRequest("carol@example.test"), Cancel);
        var unknown = await client.PostAsJsonAsync($"{board.Url}/members", new AddMemberRequest("nobody@example.test"), Cancel);

        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Equal(["Alice Berg", "Carol Dahl"], (await board.ReadAsync()).Members.Select(m => m.DisplayName));
    }

    [Fact]
    public async Task A_removed_member_loses_access_and_their_assignments()
    {
        var (client, board) = await NewBoardAsync();
        var email = await fixture.CreateUserAsync();
        await board.AddMemberAsync(email);
        var person = await fixture.SignInAsync(email);
        var cardId = await board.AddCardAsync(await board.AddListAsync("To do"), "Card");
        var userId = (await board.ReadAsync()).Members.Single(m => m.Email == email).UserId;
        await board.UpdateCardAsync(cardId, TestBoard.Unchanged(await board.ReadCardAsync(cardId)) with { AssigneeIds = [userId] });
        var opened = await board.ReadCardAsync(cardId);

        var response = await client.DeleteAsync($"{board.Url}/members/{userId}", Cancel);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await person.GetAsync(board.Url, Cancel)).StatusCode);
        Assert.Empty((await board.ReadCardAsync(cardId)).AssigneeIds);
        // A dialog opened before the removal must not save the old assignment back.
        Assert.Equal(HttpStatusCode.Conflict, (await board.UpdateCardAsync(cardId, TestBoard.Unchanged(opened))).StatusCode);
    }

    [Fact]
    public async Task The_owner_cannot_be_removed()
    {
        var (client, board) = await NewBoardAsync();
        var owner = (await board.ReadAsync()).Members.Single();

        var response = await client.DeleteAsync($"{board.Url}/members/{owner.UserId}", Cancel);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Single((await board.ReadAsync()).Members);
    }

    [Fact]
    public async Task Deleting_a_board_removes_everything_on_it()
    {
        var (client, board) = await NewBoardAsync();
        var list = await board.AddListAsync("To do");
        var cardId = await board.AddCardAsync(list, "Card");
        var label = await board.AddLabelAsync("Label");
        var card = TestBoard.Unchanged(await board.ReadCardAsync(cardId));
        await board.UpdateCardAsync(cardId, card with { LabelIds = [label], Checklist = [new("item", false)] });

        var response = await client.DeleteAsync(board.Url, Cancel);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(board.Url, Cancel)).StatusCode);
        Assert.False(await fixture.QueryAsync(db => db.Lists.AnyAsync(l => l.BoardId == board.Id, Cancel)));
        Assert.False(await fixture.QueryAsync(db => db.ChecklistItems.AnyAsync(i => i.CardId == cardId, Cancel)));
        Assert.False(await fixture.QueryAsync(db => db.CardLabels.AnyAsync(l => l.CardId == cardId, Cancel)));
    }
}
