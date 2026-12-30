using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;

namespace TaskBoard.Tests;

public sealed class CardTests(Database database)
{
    private App App => database.App;

    [Fact]
    public async Task Cards_move_within_and_between_lists()
    {
        var ct = TestContext.Current.CancellationToken;
        using var alice = await App.SignInAsync("alice");
        var boardId = await alice.CreateBoardAsync("Moves");
        var left = await alice.CreateListAsync(boardId, "Left");
        var right = await alice.CreateListAsync(boardId, "Right");
        var a = await alice.CreateCardAsync(left, "A");
        var b = await alice.CreateCardAsync(left, "B");
        var c = await alice.CreateCardAsync(left, "C");

        async Task<string> Move(Guid card, Guid list, Guid? before)
        {
            (await alice.PostAsJsonAsync($"/api/cards/{card}/move", new MoveCardRequest(list, before), ct)).EnsureSuccessStatusCode();
            return await alice.LayoutAsync(boardId);
        }

        Assert.Equal("C A B | ", await Move(c, left, a));
        Assert.Equal("A B C | ", await Move(c, left, null));
        Assert.Equal("A C | B", await Move(b, right, null));
        Assert.Equal("C | A B", await Move(a, right, b));
        // An anchor that is no longer in the target list means "at the end".
        Assert.Equal(" | A B C", await Move(c, right, Guid.NewGuid()));
    }

    [Fact]
    public async Task Lists_can_be_reordered_and_renamed()
    {
        var ct = TestContext.Current.CancellationToken;
        using var alice = await App.SignInAsync("alice");
        var boardId = await alice.CreateBoardAsync("Lists");
        await alice.CreateListAsync(boardId, "One");
        await alice.CreateListAsync(boardId, "Two");
        var three = await alice.CreateListAsync(boardId, "Three");

        (await alice.PostAsJsonAsync($"/api/lists/{three}/move", new MoveListRequest(0), ct)).EnsureSuccessStatusCode();
        (await alice.PutAsJsonAsync($"/api/lists/{three}", new RenameListRequest("  First  "), ct)).EnsureSuccessStatusCode();

        Assert.Equal(["First", "One", "Two"], (await alice.GetBoardAsync(boardId)).Lists.Select(l => l.Name));
    }

    [Fact]
    public async Task All_fields_of_a_card_are_stored()
    {
        var ct = TestContext.Current.CancellationToken;
        using var alice = await App.SignInAsync("alice");
        var boardId = await alice.CreateBoardAsync("Fields");
        var todo = await alice.CreateListAsync(boardId, "Todo");
        var done = await alice.CreateListAsync(boardId, "Done");
        await alice.CreateCardAsync(done, "Already there");
        var cardId = await alice.CreateCardAsync(todo, "Card");
        var board = await alice.GetBoardAsync(boardId);
        var labels = new List<Guid> { board.Labels[2].Id, board.Labels[0].Id };

        var update = new UpdateCardRequest("New title", "Text", new DateOnly(2030, 1, 31), done, labels,
            [board.Members[0].UserId], [new(null, "one", true), new(null, "two", false)], 0);
        (await alice.PutAsJsonAsync($"/api/cards/{cardId}", update, ct)).EnsureSuccessStatusCode();

        var card = await alice.GetCardAsync(cardId);
        Assert.Equal(("New title", "Text", done), (card.Title, card.Description, card.ListId));
        Assert.Equal(new DateOnly(2030, 1, 31), card.DueDate);
        Assert.Equal(labels, card.LabelIds);
        Assert.Single(card.AssigneeIds);
        Assert.Equal(["one", "two"], card.Checklist.Select(i => i.Text));
        Assert.Equal("Already there New title", (await alice.LayoutAsync(boardId)).Split(" | ")[1]);

        // Reorder, rename and drop checklist items, keeping the identity of the ones that stay.
        var kept = card.Checklist[1];
        var edit = card.ToUpdate() with { Checklist = [new(null, "zero", false), kept with { Text = "two!", IsDone = true }] };
        (await alice.PutAsJsonAsync($"/api/cards/{cardId}", edit, ct)).EnsureSuccessStatusCode();

        var edited = await alice.GetCardAsync(cardId);
        Assert.Equal(["zero", "two!"], edited.Checklist.Select(i => i.Text));
        Assert.Equal(kept.Id, edited.Checklist[1].Id);
        Assert.True(edited.Checklist[1].IsDone);
    }

    [Fact]
    public async Task Saving_an_outdated_card_is_a_conflict_but_moving_it_is_not_an_edit()
    {
        var ct = TestContext.Current.CancellationToken;
        using var alice = await App.SignInAsync("alice");
        var boardId = await alice.CreateBoardAsync("Conflicts");
        var one = await alice.CreateListAsync(boardId, "One");
        var two = await alice.CreateListAsync(boardId, "Two");
        var cardId = await alice.CreateCardAsync(one, "Card");
        var opened = await alice.GetCardAsync(cardId);

        (await alice.PostAsJsonAsync($"/api/cards/{cardId}/move", new MoveCardRequest(two, null), ct)).EnsureSuccessStatusCode();
        var first = await alice.PutAsJsonAsync($"/api/cards/{cardId}", opened.ToUpdate() with { Title = "First" }, ct);
        var second = await alice.PutAsJsonAsync($"/api/cards/{cardId}", opened.ToUpdate() with { Title = "Second" }, ct);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        // The save did not move the card back.
        Assert.Equal(" | First", await alice.LayoutAsync(boardId));
    }

    [Fact]
    public async Task Invalid_input_and_foreign_references_are_refused()
    {
        var ct = TestContext.Current.CancellationToken;
        using var alice = await App.SignInAsync("alice");
        var boardId = await alice.CreateBoardAsync("Validation");
        var otherBoard = await alice.GetBoardAsync(await alice.CreateBoardAsync("Other"));
        var listId = await alice.CreateListAsync(boardId, "List");
        var card = await alice.GetCardAsync(await alice.CreateCardAsync(listId, "Card"));
        using var carol = await App.SignInAsync("carol");
        var carolId = (await carol.GetBoardAsync(await carol.CreateBoardAsync())).Members[0].UserId;

        UpdateCardRequest[] updates =
        [
            card.ToUpdate() with { Title = "  " },
            card.ToUpdate() with { Title = new string('x', Limits.CardTitle + 1) },
            card.ToUpdate() with { LabelIds = [otherBoard.Labels[0].Id] },
            card.ToUpdate() with { AssigneeIds = [carolId] },
            card.ToUpdate() with { Checklist = [new(null, "", false)] },
        ];

        foreach (var update in updates)
        {
            var response = await alice.PutAsJsonAsync($"/api/cards/{card.Id}", update, ct);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        var duplicate = await alice.PostAsJsonAsync($"/api/boards/{boardId}/labels", new CreateLabelRequest("design", LabelColor.Red), ct);
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
    }

    [Fact]
    public async Task Deleting_cards_while_others_are_moved_causes_no_errors()
    {
        var ct = TestContext.Current.CancellationToken;
        using var alice = await App.SignInAsync("alice");
        var boardId = await alice.CreateBoardAsync("Busy");
        var listId = await alice.CreateListAsync(boardId, "List");
        var cards = new List<Guid>();
        for (var i = 0; i < 30; i++)
        {
            cards.Add(await alice.CreateCardAsync(listId, $"Card {i}"));
        }

        // Every move renumbers the whole list, including cards that are being deleted.
        var moves = cards.Take(15).Select(id => alice.PostAsJsonAsync($"/api/cards/{id}/move", new MoveCardRequest(listId, null), ct));
        var deletes = cards.Skip(15).Select(id => alice.DeleteAsync($"/api/cards/{id}", ct));
        var responses = await Task.WhenAll(moves.Concat(deletes));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.NoContent, response.StatusCode));
        Assert.Equal(15, (await alice.GetBoardAsync(boardId)).Lists[0].Cards.Count);
    }

    [Fact]
    public async Task Changes_survive_a_restart_of_the_application()
    {
        Guid boardId;
        await using (var first = database.Start())
        {
            using var alice = await first.SignInAsync("alice");
            boardId = await alice.CreateBoardAsync("Durable");
            await alice.CreateCardAsync(await alice.CreateListAsync(boardId, "List"), "Still here");
        }

        await using var second = database.Start();
        using var again = await second.SignInAsync("alice");

        Assert.Equal("Still here", await again.LayoutAsync(boardId));
        // Starting again must not seed a second time.
        Assert.Single((await again.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards", TestContext.Current.CancellationToken))!,
            b => b.Name == "Website relaunch");
    }
}
