using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared.Boards;
using TaskBoard.Shared.Cards;
using TaskBoard.Shared.Lists;

namespace TaskBoard.Api.Tests;

public class CardMoveTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    /// <summary>A Board of its own for one test, with the Cards a, b, c in "From" and x, y in "To".</summary>
    private async Task<(HttpClient Client, string Url)> NewBoard()
    {
        var client = await app.SignInAsync();
        var url = (await client.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Moves"))).Headers.Location!.ToString();
        foreach (var (list, titles) in new[] { ("From", "abc"), ("To", "xy") })
        {
            await client.PostAsJsonAsync($"{url}/lists", new ListNameRequest(list));
            var listId = (await Read(client, url)).Lists.Single(l => l.Name == list).Id;
            foreach (var title in titles)
                await client.PostAsJsonAsync($"{url}/lists/{listId}/cards", new AddCardRequest(title.ToString()));
        }

        return (client, url);
    }

    private static async Task<BoardDetails> Read(HttpClient client, string url) =>
        (await client.GetFromJsonAsync<BoardDetails>(url))!;

    private static string Titles(BoardDetails board, string list) =>
        string.Concat(board.Lists.Single(l => l.Name == list).Cards.Select(c => c.Title));

    private static CardSummary Card(BoardDetails board, string title) =>
        board.Lists.SelectMany(l => l.Cards).Single(c => c.Title == title);

    /// <summary>Drags a Card as someone who sees <paramref name="seen"/>.</summary>
    private static Task<HttpResponseMessage> Move(
        HttpClient client, string url, BoardDetails seen, string card, string list, string? before = null)
    {
        var from = seen.Lists.Single(l => l.Cards.Any(c => c.Title == card));
        var request = new MoveCardRequest(
            seen.Lists.Single(l => l.Name == list).Id, before is null ? null : Card(seen, before).Id,
            from.Id, Card(seen, card).Rank);
        return client.PostAsJsonAsync($"{url}/cards/{Card(seen, card).Id}/move", request);
    }

    [Theory]
    [InlineData("c", "From", "a", "cab", "xy")]
    [InlineData("a", "From", null, "bca", "xy")]
    [InlineData("a", "From", "c", "bac", "xy")]
    [InlineData("b", "To", "x", "ac", "bxy")]
    [InlineData("b", "To", "y", "ac", "xby")]
    [InlineData("b", "To", null, "ac", "xyb")]
    public async Task A_Card_is_moved_to_its_new_place_and_the_others_keep_their_order(
        string card, string list, string? before, string from, string to)
    {
        var (client, url) = await NewBoard();

        var response = await Move(client, url, await Read(client, url), card, list, before);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var after = await Read(client, url);
        Assert.Equal((from, to), (Titles(after, "From"), Titles(after, "To")));
    }

    [Fact]
    public async Task A_drag_of_a_Card_that_has_since_been_moved_is_refused()
    {
        var (client, url) = await NewBoard();
        var seen = await Read(client, url);
        await Move(client, url, seen, "a", "To");

        var response = await Move(client, url, seen, "a", "From");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("xya", Titles(await Read(client, url), "To"));
    }

    [Fact]
    public async Task Edits_and_moves_of_other_Cards_do_not_block_a_drag()
    {
        var (client, url) = await NewBoard();
        var seen = await Read(client, url);
        var cardUrl = $"{url}/cards/{Card(seen, "b").Id}";
        var fields = (await client.GetFromJsonAsync<CardFields>(cardUrl))!;
        await client.PutAsJsonAsync(cardUrl, fields with { Description = "Edited meanwhile" });
        await Move(client, url, seen, "a", "To");

        var response = await Move(client, url, seen, "b", "To", "x");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("bxya", Titles(await Read(client, url), "To"));
    }

    [Fact]
    public async Task A_move_makes_an_open_card_dialog_out_of_date()
    {
        var (client, url) = await NewBoard();
        var seen = await Read(client, url);
        var cardUrl = $"{url}/cards/{Card(seen, "a").Id}";
        var opened = (await client.GetFromJsonAsync<CardFields>(cardUrl))!;
        await Move(client, url, seen, "a", "From");

        var response = await client.PutAsJsonAsync(cardUrl, opened with { Title = "Late" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Dropping_a_Card_where_it_already_is_changes_nothing()
    {
        var (client, url) = await NewBoard();
        var seen = await Read(client, url);
        var cardUrl = $"{url}/cards/{Card(seen, "a").Id}";
        var opened = (await client.GetFromJsonAsync<CardFields>(cardUrl))!;

        var response = await Move(client, url, seen, "a", "From", "b");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equivalent(opened, await client.GetFromJsonAsync<CardFields>(cardUrl), strict: true);
    }

    [Fact]
    public async Task A_Card_cannot_be_moved_to_another_Board_or_by_a_non_Member()
    {
        var (client, url) = await NewBoard();
        var (_, otherUrl) = await NewBoard();
        var seen = await Read(client, url);
        var card = Card(seen, "a");
        var from = seen.Lists[0].Id;
        var carol = await app.SignInAsync(TaskBoardApp.Carol);

        var toOtherBoard = await client.PostAsJsonAsync($"{url}/cards/{card.Id}/move",
            new MoveCardRequest((await Read(client, otherUrl)).Lists[0].Id, null, from, card.Rank));
        var asNonMember = await carol.PostAsJsonAsync($"{url}/cards/{card.Id}/move",
            new MoveCardRequest(seen.Lists[1].Id, null, from, card.Rank));

        Assert.Equal(HttpStatusCode.Conflict, toOtherBoard.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, asNonMember.StatusCode);
        Assert.Equal("abc", Titles(await Read(client, url), "From"));
    }

    private static Task<HttpResponseMessage> Archive(HttpClient client, string url, BoardDetails board, string card) =>
        client.PostAsync($"{url}/cards/{Card(board, card).Id}/archive", null);

    [Fact]
    public async Task A_drag_of_an_Archived_Card_is_refused_though_its_place_is_as_seen()
    {
        var (client, url) = await NewBoard();
        var seen = await Read(client, url);
        await Archive(client, url, seen, "a");

        var response = await Move(client, url, seen, "a", "To");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("xy", Titles(await Read(client, url), "To"));
    }

    [Theory]
    [InlineData("b", "c", null)] // Already at the bottom: only the Archived c is below.
    [InlineData("a", "b", "c")] // Already in front of c: only the Archived b is between.
    public async Task Archived_Cards_do_not_count_as_neighbours_of_a_drop(string card, string archived, string? before)
    {
        var (client, url) = await NewBoard();
        var seen = await Read(client, url);
        await Archive(client, url, seen, archived);
        var cardUrl = $"{url}/cards/{Card(seen, card).Id}";
        var opened = (await client.GetFromJsonAsync<CardFields>(cardUrl))!;

        var response = await Move(client, url, seen, card, "From", before);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equivalent(opened, await client.GetFromJsonAsync<CardFields>(cardUrl), strict: true);
    }
}
