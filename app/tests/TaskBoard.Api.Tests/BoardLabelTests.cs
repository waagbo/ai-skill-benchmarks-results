using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared.Boards;
using TaskBoard.Shared.Cards;
using TaskBoard.Shared.Labels;

namespace TaskBoard.Api.Tests;

public class BoardLabelTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    /// <summary>A Board of its own for one test.</summary>
    private static async Task<(string Url, BoardDetails Board)> NewBoard(HttpClient client)
    {
        var created = await client.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Labelled"));
        var url = created.Headers.Location!.ToString();
        return (url, await Read(client, url));
    }

    private static async Task<BoardDetails> Read(HttpClient client, string url) =>
        (await client.GetFromJsonAsync<BoardDetails>(url))!;

    private static Task<HttpResponseMessage> Add(HttpClient client, string url, string name, LabelColor color = LabelColor.Pink) =>
        client.PostAsJsonAsync($"{url}/labels", new AddLabelRequest(name, color));

    private static Task<HttpResponseMessage> Rename(HttpClient client, string url, Guid labelId, string name) =>
        client.PutAsJsonAsync($"{url}/labels/{labelId}/name", new RenameLabelRequest(name));

    private static string[] Names(BoardDetails board) => [.. board.Labels.Select(l => l.Name)];

    [Fact]
    public async Task A_new_Label_has_the_name_and_colour_given()
    {
        var client = await app.SignInAsync();
        var (url, _) = await NewBoard(client);

        var response = await Add(client, url, "  Legal ", LabelColor.Blue);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var added = (await response.Content.ReadFromJsonAsync<LabelInfo>())!;
        Assert.Equal(("Legal", LabelColor.Blue), (added.Name, added.Color));
        Assert.Contains(added, (await Read(client, url)).Labels);
    }

    [Fact]
    public async Task A_renamed_Label_keeps_its_colour_and_stays_on_its_Cards_without_changing_them()
    {
        var client = await app.SignInAsync();
        var (url, board) = await NewBoard(client);
        var design = board.Labels.Single(l => l.Name == "Design");
        var list = (await (await client.PostAsJsonAsync($"{url}/lists", new { name = "Todo" }))
            .Content.ReadFromJsonAsync<Shared.Lists.ListInfo>())!;
        var cardUrl = (await client.PostAsJsonAsync($"{url}/lists/{list.Id}/cards", new AddCardRequest("Logo")))
            .Headers.Location!.ToString();
        var opened = (await client.GetFromJsonAsync<CardFields>(cardUrl))!;
        await client.PutAsJsonAsync(cardUrl, opened with { LabelIds = [design.Id] });
        var beforeRename = (await client.GetFromJsonAsync<CardFields>(cardUrl))!;

        var response = await Rename(client, url, design.Id, " Visuals ");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Contains(design with { Name = "Visuals" }, (await Read(client, url)).Labels);
        var save = await client.PutAsJsonAsync(cardUrl, beforeRename with { Title = "New logo" });
        Assert.Equal(HttpStatusCode.NoContent, save.StatusCode);
        Assert.Equal([design.Id], (await Read(client, url)).Lists[0].Cards[0].LabelIds);
    }

    [Fact]
    public async Task Names_are_unique_on_a_Board_whatever_their_case()
    {
        var client = await app.SignInAsync();
        var (url, board) = await NewBoard(client);
        var research = board.Labels.Single(l => l.Name == "Research");

        var added = await Add(client, url, " design ");
        var renamed = await Rename(client, url, research.Id, "DESIGN");
        var ownName = await Rename(client, url, research.Id, "RESEARCH");

        Assert.Equal(HttpStatusCode.BadRequest, added.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, renamed.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, ownName.StatusCode);
        Assert.Equal(["Content", "Design", "Development", "Marketing", "RESEARCH"], Names(await Read(client, url)));
        var elsewhere = await NewBoard(client);
        Assert.Equal(HttpStatusCode.Created, (await Add(client, elsewhere.Url, "Legal")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await Add(client, url, "Legal")).StatusCode);
    }

    [Fact]
    public async Task Of_several_additions_of_one_name_at_once_only_one_succeeds()
    {
        var client = await app.SignInAsync();
        var (url, _) = await NewBoard(client);

        var responses = await Task.WhenAll(Enumerable.Range(0, 8)
            .Select(i => Add(client, url, i % 2 == 0 ? "Legal" : "legal")));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(7, responses.Count(r => r.StatusCode == HttpStatusCode.BadRequest));
    }

    [Theory]
    [InlineData("  ", "Pink")]
    [InlineData("123456789012345678901234567890123456789012345678901", "Pink")]
    [InlineData("Legal", "Orange")]
    [InlineData("Legal", "17")]
    public async Task A_Label_needs_a_usable_name_and_a_colour_of_the_design(string name, string color)
    {
        var client = await app.SignInAsync();
        var (url, board) = await NewBoard(client);

        var response = await client.PostAsJsonAsync($"{url}/labels", new { name, color });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(Names(board), Names(await Read(client, url)));
    }

    [Fact]
    public async Task Labels_are_changed_only_through_their_own_Board_and_by_Members()
    {
        var alice = await app.SignInAsync();
        var (url, board) = await NewBoard(alice);
        var carol = await app.SignInAsync(TaskBoardApp.Carol);
        var (hers, _) = await NewBoard(carol);
        var labelId = board.Labels[0].Id;

        Assert.Equal(HttpStatusCode.NotFound, (await Add(carol, url, "Sneaky")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Rename(carol, url, labelId, "Sneaky")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Rename(carol, hers, labelId, "Sneaky")).StatusCode);
        Assert.Equal(Names(board), Names(await Read(alice, url)));
    }
}
