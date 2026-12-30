using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;
using static TaskBoard.Tests.Api;

namespace TaskBoard.Tests;

public sealed class BoardTests(AppFixture app)
{
    [Fact]
    public async Task The_seeded_board_matches_the_task_description()
    {
        var alice = await app.SignInAsync(AppFixture.Alice);
        var summaries = await alice.GetFromJsonAsync<List<BoardSummary>>("/api/boards", Ct);
        var board = await alice.GetBoardAsync(summaries!.Single(b => b.Name == "Website relaunch").Id);
        var today = DateOnly.FromDateTime(DateTime.Now);
        var labels = board.Labels.ToDictionary(l => l.Id, l => l.Name);
        var people = board.Members.ToDictionary(m => m.UserId, m => m.Name.Split(' ')[0]);

        var actual = board.Lists.SelectMany(list => list.Cards.Select(c => string.Join(" | ",
            list.Name,
            c.Title,
            string.Join(", ", c.LabelIds.Select(id => labels[id])),
            c.DueDate is { } due ? (due.DayNumber - today.DayNumber).ToString() : "",
            c.ChecklistTotal > 0 ? $"{c.ChecklistDone} of {c.ChecklistTotal}" : "",
            string.Join(", ", c.AssigneeIds.Select(id => people[id]).Order()))));

        Assert.Equal(
        [
            "Backlog | Write the redirect map | Content |  |  | ",
            "Backlog | Choose an analytics tool | Research | 14 |  | Bob",
            "Backlog | Collect customer quotes | Content, Marketing |  | 0 of 4 | ",
            "In progress | Design the pricing page | Design | 2 | 3 of 5 | Alice",
            "In progress | Move the blog to the new CMS | Development, Content | -1 | 6 of 9 | Alice, Bob",
            "Review | Accessibility audit | Design, Research | 1 | 4 of 4 | Bob",
            "Review | Contact form with spam filter | Development |  |  | Alice",
            "Done | Set up the staging environment | Development |  | 3 of 3 | Bob",
        ], actual);
    }

    [Fact]
    public async Task Cards_move_within_and_between_lists()
    {
        var alice = await app.SignInAsync(AppFixture.Alice);
        var boardId = await alice.CreateBoardAsync("Left", "Right");
        var lists = (await alice.GetBoardAsync(boardId)).Lists;
        var (left, right) = (lists[0].Id, lists[1].Id);
        var a = await alice.AddCardAsync(boardId, left, "a");
        var b = await alice.AddCardAsync(boardId, left, "b");
        var c = await alice.AddCardAsync(boardId, left, "c");

        await alice.MoveCardAsync(boardId, c, left, before: a);
        Assert.Equal(["c", "a", "b"], (await alice.GetBoardAsync(boardId)).Lists[0].Titles());

        await alice.MoveCardAsync(boardId, c, left);
        await alice.MoveCardAsync(boardId, a, right);
        await alice.MoveCardAsync(boardId, b, right, before: a);

        var after = await alice.GetBoardAsync(boardId);
        Assert.Equal(["c"], after.Lists[0].Titles());
        Assert.Equal(["b", "a"], after.Lists[1].Titles());
    }

    [Fact]
    public async Task Simultaneous_moves_leave_every_card_in_one_well_defined_place()
    {
        var alice = await app.SignInAsync(AppFixture.Alice);
        var boardId = await alice.CreateBoardAsync("Left", "Right");
        var lists = (await alice.GetBoardAsync(boardId)).Lists;
        var cards = new List<Guid>();
        for (var i = 0; i < 8; i++)
        {
            cards.Add(await alice.AddCardAsync(boardId, lists[0].Id, $"{i}"));
        }

        await Task.WhenAll(cards.Select(id => alice.MoveCardAsync(boardId, id, lists[1].Id)));

        var after = await alice.GetBoardAsync(boardId);
        Assert.Empty(after.Lists[0].Cards);
        Assert.Equal(8, after.Lists[1].Cards.Select(c => c.Id).Distinct().Count());
    }

    [Fact]
    public async Task Lists_can_be_renamed_and_reordered()
    {
        var alice = await app.SignInAsync(AppFixture.Alice);
        var boardId = await alice.CreateBoardAsync("One", "Two", "Three");
        var lists = (await alice.GetBoardAsync(boardId)).Lists;

        (await alice.PostAsJsonAsync($"/api/boards/{boardId}/lists/{lists[2].Id}/move", new MoveListRequest(0), Ct))
            .EnsureSuccessStatusCode();
        (await alice.PutAsJsonAsync($"/api/boards/{boardId}/lists/{lists[0].Id}", new RenameListRequest("First"), Ct))
            .EnsureSuccessStatusCode();

        Assert.Equal(["Three", "First", "Two"], (await alice.GetBoardAsync(boardId)).Lists.Select(l => l.Name));
    }

    [Fact]
    public async Task The_dialog_saves_every_field()
    {
        var alice = await app.SignInAsync(AppFixture.Alice);
        var boardId = await alice.CreateBoardAsync("Todo", "Doing");
        var board = await alice.GetBoardAsync(boardId);
        var cardId = await alice.AddCardAsync(boardId, board.Lists[0].Id, "Draft");
        var card = await alice.GetCardAsync(boardId, cardId);

        var response = await alice.SaveCardAsync(boardId, card with
        {
            Title = "  Final  ",
            Description = "Text",
            DueDate = new DateOnly(2030, 5, 1),
            LabelIds = [board.Labels[2].Id, board.Labels[0].Id],
            AssigneeIds = [board.Members[0].UserId],
            Checklist = [new(null, "one", true), new(null, "two", false)],
        }, new MoveCardRequest(board.Lists[1].Id, null));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var saved = await alice.GetCardAsync(boardId, cardId);
        Assert.Equal("Final", saved.Title);
        Assert.Equal("Text", saved.Description);
        Assert.Equal(new DateOnly(2030, 5, 1), saved.DueDate);
        Assert.Equal([board.Labels[2].Id, board.Labels[0].Id], saved.LabelIds);
        Assert.Equal([board.Members[0].UserId], saved.AssigneeIds);
        Assert.Equal(["one", "two"], saved.Checklist.Select(i => i.Text));
        Assert.Equal(board.Lists[1].Id, saved.ListId);

        // Reorder, tick and remove checklist items.
        (await alice.SaveCardAsync(boardId, saved with { Checklist = [saved.Checklist[1] with { Done = true }] }))
            .EnsureSuccessStatusCode();
        var item = Assert.Single((await alice.GetCardAsync(boardId, cardId)).Checklist);
        Assert.Equal(("two", true), (item.Text, item.Done));
    }

    [Fact]
    public async Task Saving_over_somebody_elses_change_is_refused()
    {
        var alice = await app.SignInAsync(AppFixture.Alice);
        var boardId = await alice.CreateBoardAsync("Todo");
        var listId = (await alice.GetBoardAsync(boardId)).Lists[0].Id;
        var cardId = await alice.AddCardAsync(boardId, listId, "Draft");
        var opened = await alice.GetCardAsync(boardId, cardId);

        (await alice.SaveCardAsync(boardId, opened with { Title = "Theirs" })).EnsureSuccessStatusCode();
        var second = await alice.SaveCardAsync(boardId, opened with { Title = "Mine" });

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal("Theirs", (await alice.GetCardAsync(boardId, cardId)).Title);
    }

    [Fact]
    public async Task Removing_a_card_archives_it_and_it_can_be_restored()
    {
        var alice = await app.SignInAsync(AppFixture.Alice);
        var boardId = await alice.CreateBoardAsync("Todo");
        var listId = (await alice.GetBoardAsync(boardId)).Lists[0].Id;
        var first = await alice.AddCardAsync(boardId, listId, "first");
        await alice.AddCardAsync(boardId, listId, "second");

        (await alice.PostAsync($"/api/boards/{boardId}/cards/{first}/archive", null, Ct)).EnsureSuccessStatusCode();

        Assert.Equal(["second"], (await alice.GetBoardAsync(boardId)).Lists[0].Titles());
        var archived = await alice.GetFromJsonAsync<List<ArchivedCardDto>>($"/api/boards/{boardId}/archived-cards", Ct);
        Assert.Equal("first", Assert.Single(archived!).Title);

        (await alice.PostAsync($"/api/boards/{boardId}/cards/{first}/restore", null, Ct)).EnsureSuccessStatusCode();

        Assert.Equal(["second", "first"], (await alice.GetBoardAsync(boardId)).Lists[0].Titles());
    }

    [Fact]
    public async Task Label_names_are_unique_on_a_board_and_can_be_changed()
    {
        var alice = await app.SignInAsync(AppFixture.Alice);
        var boardId = await alice.CreateBoardAsync();
        var labels = $"/api/boards/{boardId}/labels";
        var design = (await alice.GetBoardAsync(boardId)).Labels.Single(l => l.Name == "Design");

        var duplicate = await alice.PostAsJsonAsync(labels, new CreateLabelRequest("design", LabelColor.Pink), Ct);
        var renamed = await alice.PutAsJsonAsync($"{labels}/{design.Id}", new RenameLabelRequest("Visuals"), Ct);

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal(HttpStatusCode.OK, renamed.StatusCode);
        Assert.Contains((await alice.GetBoardAsync(boardId)).Labels, l => l is { Name: "Visuals", Color: LabelColor.Amber });
    }
}
