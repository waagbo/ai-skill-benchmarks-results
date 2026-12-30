using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;

namespace TaskBoard.Tests;

[Collection(AppCollection.Name)]
public sealed class BoardTests(AppFixture app)
{
    private static string Titles(BoardDto board) => string.Join(
        " / ", board.Lists.Select(l => $"{l.Name}: {string.Join(", ", l.Cards.Select(c => c.Title))}"));

    [Fact]
    public async Task The_seed_matches_the_task_description()
    {
        using var alice = await app.SignedInAsync(AppFixture.Alice);
        var summary = (await alice.GetFromJsonAsync<List<BoardSummaryDto>>("api/boards"))!
            .Single(b => b.Name == "Website relaunch");
        var board = await alice.BoardAsync(summary.Id);
        var today = DateOnly.FromDateTime(DateTime.Today);

        Assert.Equal(
            [("Alice Berg", BoardRole.Owner), ("Bob Lind", BoardRole.Member)],
            board.Members.Select(m => (m.Name, m.Role)));
        Assert.Equal(["Backlog", "In progress", "Review", "Done"], board.Lists.Select(l => l.Name));

        var rows = board.Lists.SelectMany(l => l.Cards).Select(c => string.Join('|',
            c.Title,
            string.Join(',', c.LabelIds.Select(id => board.Labels.Single(x => x.Id == id).Name)),
            c.DueDate is { } due ? (due.DayNumber - today.DayNumber).ToString() : "",
            c.ChecklistTotal > 0 ? $"{c.ChecklistDone} of {c.ChecklistTotal}" : "",
            string.Join(',', c.AssigneeIds.Select(id => board.Members.Single(m => m.Id == id).Name.Split(' ')[0]))));

        Assert.Equal(
            [
                "Write the redirect map|Content|||",
                "Choose an analytics tool|Research|14||Bob",
                "Collect customer quotes|Content,Marketing||0 of 4|",
                "Design the pricing page|Design|2|3 of 5|Alice",
                "Move the blog to the new CMS|Development,Content|-1|6 of 9|Alice,Bob",
                "Accessibility audit|Design,Research|1|4 of 4|Bob",
                "Contact form with spam filter|Development|||Alice",
                "Set up the staging environment|Development||3 of 3|Bob",
            ],
            rows);
    }

    [Fact]
    public async Task Cards_keep_their_order_through_moves_and_removal()
    {
        using var alice = await app.SignedInAsync(AppFixture.Alice);
        var board = await alice.CreateBoardAsync();
        var left = await alice.CreateListAsync(board, "Left");
        var right = await alice.CreateListAsync(board, "Right");
        var a = await alice.CreateCardAsync(board, left, "a");
        var b = await alice.CreateCardAsync(board, left, "b");
        var c = await alice.CreateCardAsync(board, left, "c");

        async Task MoveAsync(Guid card, Guid list, Guid? before) => Assert.Equal(
            HttpStatusCode.NoContent,
            await alice.PostAsJsonAsync($"api/boards/{board}/cards/{card}/move", new MoveCardRequest(list, before))
                .StatusAsync());

        await MoveAsync(c, left, a);
        Assert.Equal("Left: c, a, b / Right: ", Titles(await alice.BoardAsync(board)));

        await MoveAsync(a, left, null);
        Assert.Equal("Left: c, b, a / Right: ", Titles(await alice.BoardAsync(board)));

        await MoveAsync(b, right, null);
        await MoveAsync(a, right, b);
        Assert.Equal("Left: c / Right: a, b", Titles(await alice.BoardAsync(board)));

        // Onto itself changes nothing.
        await MoveAsync(a, right, a);
        Assert.Equal("Left: c / Right: a, b", Titles(await alice.BoardAsync(board)));

        await alice.DeleteAsync($"api/boards/{board}/cards/{a}");
        await alice.CreateCardAsync(board, right, "d");
        Assert.Equal("Left: c / Right: b, d", Titles(await alice.BoardAsync(board)));
    }

    [Fact]
    public async Task Cards_moved_at_the_same_time_all_arrive()
    {
        using var alice = await app.SignedInAsync(AppFixture.Alice);
        var board = await alice.CreateBoardAsync();
        var from = await alice.CreateListAsync(board, "From");
        var to = await alice.CreateListAsync(board, "To");
        var cards = new List<Guid>();
        for (var i = 0; i < 8; i++)
        {
            cards.Add(await alice.CreateCardAsync(board, from, $"card {i}"));
        }

        await Task.WhenAll(cards.Select(card => alice
            .PostAsJsonAsync($"api/boards/{board}/cards/{card}/move", new MoveCardRequest(to, null))
            .StatusAsync()));

        var lists = (await alice.BoardAsync(board)).Lists;
        Assert.Empty(lists[0].Cards);
        Assert.Equal(8, lists[1].Cards.Count);
    }

    [Fact]
    public async Task Lists_can_be_renamed_and_reordered()
    {
        using var alice = await app.SignedInAsync(AppFixture.Alice);
        var board = await alice.CreateBoardAsync();
        var first = await alice.CreateListAsync(board, "First");
        await alice.CreateListAsync(board, "Second");
        await alice.CreateListAsync(board, "Third");

        await alice.PostAsJsonAsync($"api/boards/{board}/lists/{first}/move", new MoveListRequest(99));
        await alice.PutAsJsonAsync($"api/boards/{board}/lists/{first}", new RenameListRequest("  Last  "));

        Assert.Equal(["Second", "Third", "Last"], (await alice.BoardAsync(board)).Lists.Select(l => l.Name));
    }

    [Fact]
    public async Task Saving_a_card_stores_every_field_and_refuses_a_stale_version()
    {
        using var alice = await app.SignedInAsync(AppFixture.Alice);
        var board = await alice.CreateBoardAsync();
        var list = await alice.CreateListAsync(board, "To do");
        var done = await alice.CreateListAsync(board, "Done");
        var card = await alice.CreateCardAsync(board, list, "Before");
        var data = await alice.BoardAsync(board);
        var labels = new[] { data.Labels[2].Id, data.Labels[0].Id };
        var url = $"api/boards/{board}/cards/{card}";
        var opened = await alice.CardAsync(board, card);

        var update = new UpdateCardRequest(
            "After", "Line one\r\nLine two", done, new DateOnly(2027, 3, 1), labels, [data.Members[0].Id],
            [new("first", true), new("second", false)], opened.Version);
        Assert.Equal(HttpStatusCode.NoContent, await alice.PutAsJsonAsync(url, update).StatusAsync());

        var saved = await alice.CardAsync(board, card);
        Assert.Equal("After", saved.Title);
        Assert.Equal("Line one\nLine two", saved.Description);
        Assert.Equal(done, saved.ListId);
        Assert.Equal(new DateOnly(2027, 3, 1), saved.DueDate);
        Assert.Equal(labels, saved.LabelIds);
        Assert.Equal([data.Members[0].Id], saved.AssigneeIds);
        Assert.Equal([new ChecklistItemDto("first", true), new ChecklistItemDto("second", false)], saved.Checklist);

        // Changing labels and items around again works on the stored card too.
        var second = saved.ToUpdate() with
        {
            LabelIds = [data.Labels[0].Id, data.Labels[1].Id],
            AssigneeIds = [],
            Checklist = [new("second", true)],
            DueDate = null,
        };
        Assert.Equal(HttpStatusCode.NoContent, await alice.PutAsJsonAsync(url, second).StatusAsync());
        var again = await alice.CardAsync(board, card);
        Assert.Equal(second.LabelIds, again.LabelIds);
        Assert.Empty(again.AssigneeIds);
        Assert.Equal(second.Checklist, again.Checklist);
        Assert.Null(again.DueDate);

        Assert.Equal(HttpStatusCode.Conflict, await alice.PutAsJsonAsync(url, update).StatusAsync());
    }

    [Fact]
    public async Task Labels_belong_to_a_board_and_have_unique_names()
    {
        using var alice = await app.SignedInAsync(AppFixture.Alice);
        var board = await alice.CreateBoardAsync();
        var url = $"api/boards/{board}/labels";

        var urgent = await alice.CreateAsync(url, new CreateLabelRequest("Urgent", LabelColor.Pink));

        Assert.Equal(HttpStatusCode.Conflict,
            await alice.PostAsJsonAsync(url, new CreateLabelRequest("urgent", LabelColor.Teal)).StatusAsync());
        Assert.Equal(HttpStatusCode.BadRequest,
            await alice.PostAsJsonAsync(url, new CreateLabelRequest("Odd", (LabelColor)42)).StatusAsync());
        Assert.Equal(HttpStatusCode.Conflict,
            await alice.PutAsJsonAsync($"{url}/{urgent}", new RenameLabelRequest("DESIGN")).StatusAsync());
        Assert.Equal(HttpStatusCode.NoContent,
            await alice.PutAsJsonAsync($"{url}/{urgent}", new RenameLabelRequest("Now")).StatusAsync());

        var labels = (await alice.BoardAsync(board)).Labels;
        Assert.Equal(
            ["Content", "Design", "Development", "Marketing", "Now", "Research"], labels.Select(l => l.Name));
    }

    [Theory]
    [InlineData("""{"name":"   "}""")]
    [InlineData("""{"name":null}""")]
    [InlineData("""{}""")]
    public async Task A_board_needs_a_name(string json)
    {
        using var alice = await app.SignedInAsync(AppFixture.Alice);

        var status = await alice.PostAsync(
            "api/boards", new StringContent(json, System.Text.Encoding.UTF8, "application/json")).StatusAsync();

        Assert.Equal(HttpStatusCode.BadRequest, status);
    }

    [Fact]
    public async Task Deleting_a_board_removes_everything_on_it()
    {
        using var alice = await app.SignedInAsync(AppFixture.Alice);
        var board = await alice.CreateBoardAsync();
        var list = await alice.CreateListAsync(board, "List");
        var card = await alice.CreateCardAsync(board, list, "Card");
        var data = await alice.BoardAsync(board);
        var update = (await alice.CardAsync(board, card)).ToUpdate() with
        {
            LabelIds = [data.Labels[0].Id],
            AssigneeIds = [data.Members[0].Id],
            Checklist = [new("item", false)],
        };
        await alice.PutAsJsonAsync($"api/boards/{board}/cards/{card}", update);

        Assert.Equal(HttpStatusCode.NoContent, await alice.DeleteAsync($"api/boards/{board}").StatusAsync());

        Assert.Equal(HttpStatusCode.NotFound, await alice.GetAsync($"api/boards/{board}").StatusAsync());
    }
}
