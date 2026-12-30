using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts.Boards;
using TaskBoard.Contracts.Cards;
using TaskBoard.Contracts.Lists;
using TaskBoard.IntegrationTests.Infrastructure;

namespace TaskBoard.IntegrationTests.Features.Cards;

public class CardTests(TaskBoardApp app)
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_seeded_board_has_its_eight_cards()
    {
        var alice = await app.SignInAsync(TaskBoardApp.Alice);
        var boards = await alice.GetFromJsonAsync<List<BoardSummary>>("/api/boards", Cancel);
        var board = await BoardAsync(alice, boards!.Single(board => board.Name == "Website relaunch").Id);

        var titles = board.Lists.SelectMany(list => board.Cards.Where(card => card.ListId == list.Id).Select(card => $"{list.Name}: {card.Title}"));

        Assert.Equal(
            [
                "Backlog: Write the redirect map", "Backlog: Choose an analytics tool", "Backlog: Collect customer quotes",
                "In progress: Design the pricing page", "In progress: Move the blog to the new CMS",
                "Review: Accessibility audit", "Review: Contact form with spam filter",
                "Done: Set up the staging environment",
            ],
            titles);
    }

    [Fact]
    public async Task A_save_stores_the_fields_and_a_later_save_from_the_old_version_is_refused()
    {
        var test = await NewAsync();
        var card = await test.AddAsync("Draft", test.First);
        var opened = await test.OpenAsync(card);

        var saved = await test.SaveAsync(opened, fields => { fields.Title = "  Final  "; fields.Description = "Why"; });
        var stale = await test.SaveAsync(opened, fields => fields.Title = "Overwrite");

        Assert.Equal(HttpStatusCode.NoContent, saved.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        var now = await test.OpenAsync(card);
        Assert.Equal(("Final", "Why"), (now.Fields.Title, now.Fields.Description));
    }

    [Fact]
    public async Task A_save_that_changes_nothing_leaves_others_able_to_save()
    {
        var test = await NewAsync();
        var card = await test.AddAsync("Same", test.First);
        var opened = await test.OpenAsync(card);

        await test.SaveAsync(opened, _ => { });

        Assert.Equal(HttpStatusCode.NoContent, (await test.SaveAsync(opened, fields => fields.Title = "Changed")).StatusCode);
    }

    [Fact]
    public async Task The_list_field_moves_a_card_to_the_bottom_of_the_new_list()
    {
        var test = await NewAsync();
        var card = await test.AddAsync("Mover", test.First);
        await test.AddAsync("There", test.Second);

        var response = await test.SaveAsync(await test.OpenAsync(card), fields => fields.ListId = test.Second);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["There", "Mover"], await test.TitlesAsync(test.Second));
        Assert.Empty(await test.TitlesAsync(test.First));
    }

    [Fact]
    public async Task Reordering_keeps_an_open_card_current_and_moving_to_another_list_does_not()
    {
        var test = await NewAsync();
        var top = await test.AddAsync("Top", test.First);
        var bottom = await test.AddAsync("Bottom", test.First);
        var opened = await test.OpenAsync(bottom);

        Assert.Equal(HttpStatusCode.NoContent, (await test.MoveAsync(bottom, test.First, top)).StatusCode);
        Assert.Equal(["Bottom", "Top"], await test.TitlesAsync(test.First));
        Assert.Equal(HttpStatusCode.NoContent, (await test.SaveAsync(opened, fields => fields.Title = "Bottom 2")).StatusCode);

        opened = await test.OpenAsync(bottom);
        Assert.Equal(HttpStatusCode.NoContent, (await test.MoveAsync(bottom, test.Second, null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await test.SaveAsync(opened, fields => fields.Title = "Lost")).StatusCode);
        Assert.Equal(["Bottom 2"], await test.TitlesAsync(test.Second));
    }

    [Fact]
    public async Task A_card_moved_below_another_stays_below_it_when_the_next_card_has_left_the_list()
    {
        var test = await NewAsync();
        var dragged = await test.AddAsync("A", test.First);
        var target = await test.AddAsync("B", test.First);
        var next = await test.AddAsync("C", test.First);
        await test.AddAsync("D", test.First);
        // Someone else moves the Card after the target away, unseen by the Member who is dragging.
        (await test.MoveAsync(next, test.Second, null)).EnsureSuccessStatusCode();

        var response = await test.MoveAsync(dragged, test.First, target, below: true);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["B", "A", "D"], await test.TitlesAsync(test.First));
    }

    [Fact]
    public async Task A_card_needs_a_title()
    {
        var test = await NewAsync();
        var card = await test.AddAsync("Kept", test.First);

        var added = await test.Client.PostAsJsonAsync($"{test.Url}/cards", new CreateCardRequest(test.First, "  "), Cancel);
        var saved = await test.SaveAsync(await test.OpenAsync(card), fields => fields.Title = "");

        Assert.Equal(HttpStatusCode.BadRequest, added.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, saved.StatusCode);
        Assert.Equal(["Kept"], await test.TitlesAsync(test.First));
    }

    [Fact]
    public async Task Cards_and_lists_of_another_board_are_not_found()
    {
        var alices = await NewAsync();
        var card = await alices.AddAsync("Private", alices.First);
        var carols = await NewAsync(TaskBoardApp.Carol);
        var opened = await alices.OpenAsync(card);

        foreach (var url in new[] { alices.Url, carols.Url })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await carols.Client.GetAsync($"{url}/cards/{card}", Cancel)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await carols.Client.PutAsJsonAsync($"{url}/cards/{card}", new SaveCardRequest(opened.Version, opened.Fields), Cancel)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await carols.Client.PostAsJsonAsync($"{url}/cards/{card}/move", new MoveCardRequest(carols.First, null), Cancel)).StatusCode);
        }

        var own = await carols.AddAsync("Own", carols.First);
        Assert.Equal(HttpStatusCode.NotFound, (await carols.MoveAsync(own, alices.First, null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await carols.Client.PostAsJsonAsync($"{carols.Url}/cards", new CreateCardRequest(alices.First, "In"), Cancel)).StatusCode);
        var saved = await carols.SaveAsync(await carols.OpenAsync(own), fields => fields.ListId = alices.First);
        Assert.Equal(HttpStatusCode.BadRequest, saved.StatusCode);
        Assert.Equal(["Private"], await alices.TitlesAsync(alices.First));
    }

    private static async Task<BoardDetail> BoardAsync(HttpClient client, Guid board) =>
        (await client.GetFromJsonAsync<BoardDetail>($"/api/boards/{board}", Cancel))!;

    private async Task<TestBoard> NewAsync(string user = TaskBoardApp.Alice)
    {
        var client = await app.SignInAsync(user);
        var response = await client.PostAsJsonAsync("/api/boards", new CreateBoardRequest($"Cards {Guid.NewGuid():N}"), Cancel);
        var board = (await response.Content.ReadFromJsonAsync<BoardSummary>(Cancel))!.Id;
        var lists = new List<Guid>();
        foreach (var name in new[] { "First", "Second" })
        {
            var added = await client.PostAsJsonAsync($"/api/boards/{board}/lists", new CreateListRequest(name), Cancel);
            lists.Add((await added.Content.ReadFromJsonAsync<ListSummary>(Cancel))!.Id);
        }

        return new TestBoard(client, board, lists[0], lists[1]);
    }

    private sealed record TestBoard(HttpClient Client, Guid Id, Guid First, Guid Second)
    {
        public string Url => $"/api/boards/{Id}";

        public async Task<Guid> AddAsync(string title, Guid list)
        {
            var response = await Client.PostAsJsonAsync($"{Url}/cards", new CreateCardRequest(list, title), Cancel);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<CardSummary>(Cancel))!.Id;
        }

        public async Task<CardDetail> OpenAsync(Guid card) =>
            (await Client.GetFromJsonAsync<CardDetail>($"{Url}/cards/{card}", Cancel))!;

        public Task<HttpResponseMessage> SaveAsync(CardDetail opened, Action<CardFields> edit)
        {
            var fields = opened.Fields with { };
            edit(fields);
            return Client.PutAsJsonAsync($"{Url}/cards/{opened.Id}", new SaveCardRequest(opened.Version, fields), Cancel);
        }

        public Task<HttpResponseMessage> MoveAsync(Guid card, Guid list, Guid? target, bool below = false) =>
            Client.PostAsJsonAsync($"{Url}/cards/{card}/move", new MoveCardRequest(list, target, below), Cancel);

        public async Task<IEnumerable<string>> TitlesAsync(Guid list) =>
            (await BoardAsync(Client, Id)).Cards.Where(card => card.ListId == list).Select(card => card.Title);
    }
}
