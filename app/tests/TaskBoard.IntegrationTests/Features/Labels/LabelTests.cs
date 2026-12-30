using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts.Boards;
using TaskBoard.Contracts.Cards;
using TaskBoard.Contracts.Labels;
using TaskBoard.Contracts.Lists;
using TaskBoard.IntegrationTests.Infrastructure;
using TaskBoard.Rules.Labels;

namespace TaskBoard.IntegrationTests.Features.Labels;

public class LabelTests(TaskBoardApp app)
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    private static readonly (string, LabelColour)[] Defaults =
    [
        ("Content", LabelColour.Purple), ("Design", LabelColour.Amber), ("Development", LabelColour.Blue),
        ("Marketing", LabelColour.Pink), ("Research", LabelColour.Teal),
    ];

    [Fact]
    public async Task The_seeded_cards_carry_their_labels()
    {
        var alice = await app.SignInAsync(TaskBoardApp.Alice);
        var boards = await alice.GetFromJsonAsync<List<BoardSummary>>("/api/boards", Cancel);
        var board = await BoardAsync(alice, boards!.Single(board => board.Name == "Website relaunch").Id);

        var names = board.Labels.ToDictionary(label => label.Id, label => label.Name);
        var carried = board.Cards.ToDictionary(card => card.Title, card => string.Join(", ", card.LabelIds.Select(id => names[id])));

        Assert.Equal("Content", carried["Write the redirect map"]);
        Assert.Equal("Research", carried["Choose an analytics tool"]);
        Assert.Equal("Content, Marketing", carried["Collect customer quotes"]);
        Assert.Equal("Design", carried["Design the pricing page"]);
        Assert.Equal("Development, Content", carried["Move the blog to the new CMS"]);
        Assert.Equal("Design, Research", carried["Accessibility audit"]);
        Assert.Equal("Development", carried["Contact form with spam filter"]);
        Assert.Equal("Development", carried["Set up the staging environment"]);
    }

    [Fact]
    public async Task A_card_lists_its_labels_in_the_order_they_were_put_on()
    {
        var (client, board) = await NewBoardAsync();
        var labels = (await BoardAsync(client, board)).Labels;
        var card = await NewCardAsync(client, board);

        await SaveAsync(client, board, await OpenAsync(client, board, card), [labels[4].Id, labels[1].Id]);
        await SaveAsync(client, board, await OpenAsync(client, board, card), [labels[4].Id, labels[1].Id, labels[0].Id]);

        Guid[] expected = [labels[4].Id, labels[1].Id, labels[0].Id];
        Assert.Equal(expected, (await OpenAsync(client, board, card)).Fields.LabelIds);
        Assert.Equal(expected, (await BoardAsync(client, board)).Cards.Single(other => other.Id == card).LabelIds);
    }

    [Fact]
    public async Task A_new_board_has_the_five_labels()
    {
        var (client, board) = await NewBoardAsync();

        var labels = (await BoardAsync(client, board)).Labels;

        Assert.Equal(Defaults, labels.Select(label => (label.Name, label.Colour)));
    }

    [Fact]
    public async Task Names_are_unique_within_a_board_and_colours_are_limited()
    {
        var (client, board) = await NewBoardAsync();
        var url = $"/api/boards/{board}/labels";

        var created = await client.PostAsJsonAsync(url, new CreateLabelRequest(" Sales ", LabelColour.Teal), Cancel);
        var sales = (await created.Content.ReadFromJsonAsync<LabelSummary>(Cancel))!;
        var taken = await client.PostAsJsonAsync(url, new CreateLabelRequest("design", LabelColour.Teal), Cancel);
        var blank = await client.PostAsJsonAsync(url, new CreateLabelRequest("  ", LabelColour.Teal), Cancel);
        var colour = await client.PostAsJsonAsync(url, new CreateLabelRequest("Odd", (LabelColour)7), Cancel);
        var renamedToTaken = await client.PutAsJsonAsync($"{url}/{sales.Id}", new RenameLabelRequest("Content"), Cancel);
        var recased = await client.PutAsJsonAsync($"{url}/{sales.Id}", new RenameLabelRequest("SALES"), Cancel);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, taken.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, colour.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, renamedToTaken.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, recased.StatusCode);
        Assert.Equal(6, (await BoardAsync(client, board)).Labels.Count);
        Assert.Contains((await BoardAsync(client, board)).Labels, label => label.Name == "SALES");
    }

    [Fact]
    public async Task Labels_are_put_on_and_taken_off_by_save_and_a_rename_keeps_the_card_current()
    {
        var (client, board) = await NewBoardAsync();
        var url = $"/api/boards/{board}";
        var labels = (await BoardAsync(client, board)).Labels;
        var card = await NewCardAsync(client, board);
        var opened = await OpenAsync(client, board, card);

        var renamed = await client.PutAsJsonAsync($"{url}/labels/{labels[0].Id}", new RenameLabelRequest("Copy"), Cancel);
        var put = await SaveAsync(client, board, opened, [labels[0].Id, labels[1].Id]);

        Assert.Equal(HttpStatusCode.NoContent, renamed.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, put.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await SaveAsync(client, board, opened, [])).StatusCode);
        opened = await OpenAsync(client, board, card);
        Assert.Equal(new[] { labels[0].Id, labels[1].Id }.Order(), opened.Fields.LabelIds.Order());

        Assert.Equal(HttpStatusCode.NoContent, (await SaveAsync(client, board, opened, [labels[1].Id])).StatusCode);
        Assert.Equal([labels[1].Id], (await BoardAsync(client, board)).Cards.Single().LabelIds);
    }

    [Fact]
    public async Task Labels_of_another_board_cannot_be_used()
    {
        var (client, board) = await NewBoardAsync();
        var (_, other) = await NewBoardAsync();
        var foreign = (await BoardAsync(client, other)).Labels[0].Id;
        var card = await NewCardAsync(client, board);

        var saved = await SaveAsync(client, board, await OpenAsync(client, board, card), [foreign]);
        var renamed = await client.PutAsJsonAsync($"/api/boards/{board}/labels/{foreign}", new RenameLabelRequest("Mine"), Cancel);
        var carol = await app.SignInAsync(TaskBoardApp.Carol);
        var outsider = await carol.PostAsJsonAsync($"/api/boards/{board}/labels", new CreateLabelRequest("In", LabelColour.Blue), Cancel);

        Assert.Equal(HttpStatusCode.BadRequest, saved.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, renamed.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, outsider.StatusCode);
    }

    private async Task<(HttpClient Client, Guid Board)> NewBoardAsync()
    {
        var client = await app.SignInAsync(TaskBoardApp.Alice);
        var response = await client.PostAsJsonAsync("/api/boards", new CreateBoardRequest($"Labels {Guid.NewGuid():N}"), Cancel);
        return (client, (await response.Content.ReadFromJsonAsync<BoardSummary>(Cancel))!.Id);
    }

    private static async Task<Guid> NewCardAsync(HttpClient client, Guid board)
    {
        var added = await client.PostAsJsonAsync($"/api/boards/{board}/lists", new CreateListRequest("First"), Cancel);
        var list = (await added.Content.ReadFromJsonAsync<ListSummary>(Cancel))!.Id;
        var response = await client.PostAsJsonAsync($"/api/boards/{board}/cards", new CreateCardRequest(list, "Card"), Cancel);
        return (await response.Content.ReadFromJsonAsync<CardSummary>(Cancel))!.Id;
    }

    private static async Task<BoardDetail> BoardAsync(HttpClient client, Guid board) =>
        (await client.GetFromJsonAsync<BoardDetail>($"/api/boards/{board}", Cancel))!;

    private static async Task<CardDetail> OpenAsync(HttpClient client, Guid board, Guid card) =>
        (await client.GetFromJsonAsync<CardDetail>($"/api/boards/{board}/cards/{card}", Cancel))!;

    private static Task<HttpResponseMessage> SaveAsync(HttpClient client, Guid board, CardDetail opened, IReadOnlyList<Guid> labels) =>
        client.PutAsJsonAsync($"/api/boards/{board}/cards/{opened.Id}",
            new SaveCardRequest(opened.Version, opened.Fields with { LabelIds = labels }), Cancel);
}
