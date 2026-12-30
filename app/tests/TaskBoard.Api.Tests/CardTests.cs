using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared.Boards;
using TaskBoard.Shared.Cards;
using static TaskBoard.Api.Tests.TestCards;

namespace TaskBoard.Api.Tests;

public class CardTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private static string[] Titles(BoardDetails board, string list) =>
        [.. board.Lists.Single(l => l.Name == list).Cards.Select(c => c.Title)];

    private static Task<HttpResponseMessage> Add(HttpClient client, BoardDetails board, string list, string title) =>
        client.PostAsJsonAsync(
            $"/api/boards/{board.Id}/lists/{board.Lists.Single(l => l.Name == list).Id}/cards", new AddCardRequest(title));

    [Fact]
    public async Task A_new_Card_goes_to_the_bottom_of_its_List()
    {
        var client = await app.SignInAsync(TaskBoardApp.Bob);
        var board = await SeededBoard(client);
        var before = Titles(board, "Review");

        var response = await Add(client, board, "Review", "  Check the fonts ");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        string[] expected = [.. before, "Check the fonts"];
        var after = Titles(await SeededBoard(client), "Review");
        Assert.Equal(expected, after);
    }

    [Fact]
    public async Task The_seeded_Cards_have_no_description()
    {
        var client = await app.SignInAsync();
        var board = await SeededBoard(client);
        var card = board.Lists.SelectMany(l => l.Cards).Single(c => c.Title == "Design the pricing page");

        Assert.Equal("", (await Open(client, $"/api/boards/{board.Id}/cards/{card.Id}")).Description);
    }

    [Theory]
    [InlineData("  ")]
    [InlineData(null)]
    public async Task A_Card_needs_a_title(string? title)
    {
        var client = await app.SignInAsync();
        var board = await SeededBoard(client);

        var response = await Add(client, board, "Done", title!);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var after = await SeededBoard(client);
        Assert.Equal(Titles(board, "Done"), Titles(after, "Done"));
    }

    [Fact]
    public async Task A_Card_cannot_be_added_through_another_Board_or_by_a_non_Member()
    {
        var alice = await app.SignInAsync();
        var board = await SeededBoard(alice);
        var carol = await app.SignInAsync(TaskBoardApp.Carol);
        var hers = await carol.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Carol's"));
        var listId = board.Lists[0].Id;

        var asNonMember = await carol.PostAsJsonAsync($"/api/boards/{board.Id}/lists/{listId}/cards", new AddCardRequest("Sneaky"));
        var throughOwnBoard = await carol.PostAsJsonAsync($"{hers.Headers.Location}/lists/{listId}/cards", new AddCardRequest("Sneaky"));

        Assert.Equal(HttpStatusCode.NotFound, asNonMember.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, throughOwnBoard.StatusCode);
        Assert.DoesNotContain("Sneaky", (await SeededBoard(alice)).Lists[0].Cards.Select(c => c.Title));
    }

    private static Guid ListId(BoardDetails board, string list) => board.Lists.Single(l => l.Name == list).Id;

    [Fact]
    public async Task Save_changes_the_title_and_description_and_keeps_the_place_of_the_Card()
    {
        var client = await app.SignInAsync();
        var board = await SeededBoard(client);
        var (url, fields) = await NewOpenedCard(client, "Draft");
        await Add(client, board, "Backlog", "Behind the draft");
        var order = Titles(await SeededBoard(client), "Backlog");

        var response = await client.PutAsJsonAsync(url, fields with { Title = " Final ", Description = "Two\nlines" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var saved = await Open(client, url);
        Assert.Equal(("Final", "Two\nlines", ListId(board, "Backlog")), (saved.Title, saved.Description, saved.ListId));
        string[] expected = [.. order.Select(t => t == "Draft" ? "Final" : t)];
        var after = Titles(await SeededBoard(client), "Backlog");
        Assert.Equal(expected, after);
    }

    [Fact]
    public async Task Saving_another_List_puts_the_Card_at_its_bottom_and_leaves_the_others_as_they_were()
    {
        var client = await app.SignInAsync();
        var board = await SeededBoard(client);
        var (url, fields) = await NewOpenedCard(client, "On the move");
        var before = await SeededBoard(client);

        await client.PutAsJsonAsync(url, fields with { ListId = ListId(board, "In progress") });

        var after = await SeededBoard(client);
        string[] target = [.. Titles(before, "In progress"), "On the move"];
        Assert.Equal(target, Titles(after, "In progress"));
        Assert.Equal(Titles(before, "Backlog").Where(t => t != "On the move"), Titles(after, "Backlog"));
    }

    [Fact]
    public async Task A_Save_of_an_old_version_is_refused_and_changes_nothing()
    {
        var alice = await app.SignInAsync();
        var bob = await app.SignInAsync(TaskBoardApp.Bob);
        var board = await SeededBoard(alice);
        var (url, opened) = await NewOpenedCard(alice, "Shared");
        await bob.PutAsJsonAsync(url, opened with { Description = "Bob was here" });

        var response = await alice.PutAsJsonAsync(url, opened with { Title = "Alice's", ListId = ListId(board, "Done") });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var now = await Open(alice, url);
        Assert.Equal(("Shared", "Bob was here", opened.ListId), (now.Title, now.Description, now.ListId));
        var again = await alice.PutAsJsonAsync(url, now with { Title = "Alice's" });
        Assert.Equal(HttpStatusCode.NoContent, again.StatusCode);
    }

    [Fact]
    public async Task Of_several_Saves_of_the_same_version_at_once_only_one_succeeds()
    {
        var client = await app.SignInAsync();
        var (url, opened) = await NewOpenedCard(client, "Contested");

        var responses = await Task.WhenAll(Enumerable.Range(0, 8)
            .Select(i => client.PutAsJsonAsync(url, opened with { Title = $"Writer {i}" })));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.NoContent);
        Assert.Equal(7, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Changes_to_other_Cards_do_not_block_a_Save()
    {
        var client = await app.SignInAsync();
        var board = await SeededBoard(client);
        var (url, opened) = await NewOpenedCard(client, "Untouched");
        var (otherUrl, other) = await NewOpenedCard(client, "Neighbour");
        await client.PutAsJsonAsync(otherUrl, other with { ListId = ListId(board, "Done") });

        var response = await client.PutAsJsonAsync(url, opened with { Title = "Still mine" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Theory]
    [InlineData("  ", "")]
    [InlineData("Fine", "too long")]
    public async Task A_Save_that_breaks_a_rule_changes_nothing(string title, string description)
    {
        var client = await app.SignInAsync();
        var (url, opened) = await NewOpenedCard(client, "Valid");
        if (description == "too long")
            description = new string('x', CardDescription.MaxLength + 1);

        var response = await client.PutAsJsonAsync(url, opened with { Title = title, Description = description });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equivalent(opened, await Open(client, url), strict: true);
    }

    [Fact]
    public async Task A_Card_cannot_be_saved_to_a_List_of_another_Board()
    {
        var client = await app.SignInAsync();
        var (url, opened) = await NewOpenedCard(client, "Stays");

        var response = await client.PutAsJsonAsync(url, opened with { ListId = Guid.NewGuid(), Title = "Gone" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equivalent(opened, await Open(client, url), strict: true);
    }

    [Fact]
    public async Task A_Card_is_only_reachable_through_its_own_Board_and_by_Members()
    {
        var alice = await app.SignInAsync();
        var (url, opened) = await NewOpenedCard(alice, "Private");
        var carol = await app.SignInAsync(TaskBoardApp.Carol);
        var hers = await carol.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Carol's"));
        var viaHers = $"{hers.Headers.Location}/cards/{url.Split('/')[^1]}";

        foreach (var address in new[] { url, viaHers })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await carol.GetAsync(address)).StatusCode);
            var save = await carol.PutAsJsonAsync(address, opened with { Title = "Taken" });
            Assert.Equal(HttpStatusCode.NotFound, save.StatusCode);
        }

        Assert.Equivalent(opened, await Open(alice, url), strict: true);
    }
}
