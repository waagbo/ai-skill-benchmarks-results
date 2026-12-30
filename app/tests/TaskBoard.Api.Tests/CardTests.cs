using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskBoard.Api.Tests.Infrastructure;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Api.Tests;

public sealed class CardTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private readonly CancellationToken cancel = TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_Member_adds_a_Card_to_a_List_and_it_goes_to_the_bottom()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (user, member) = await app.SignInNewUserAsync();
        var board = await owner.CreateBoardAsync();
        await app.AddMemberAsync(board.Id, user);
        var toDo = await owner.AddListAsync(board.Id, "To do");
        var done = await owner.AddListAsync(board.Id, "Done");

        await owner.AddCardAsync(board.Id, toDo.Id, "First");
        var response = await member.PostAsJsonAsync(
            $"/api/boards/{board.Id}/lists/{toDo.Id}/cards", new AddCardRequest("  Second "), cancel);
        await owner.AddCardAsync(board.Id, done.Id, "Elsewhere");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var cards = await owner.GetCardsAsync(board.Id, toDo.Id);
        Assert.Equal(["First", "Second"], cards.Select(card => card.Title));
        Assert.Equal("", cards[1].Description);
        Assert.Equal(cards[1], await owner.GetCardAsync(board.Id, cards[1].Id));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("201")]
    public async Task A_Card_without_a_title_or_with_one_that_is_too_long_is_not_added(string? title)
    {
        var (browser, board, list) = await NewListAsync();

        var response = await browser.PostAsJsonAsync(
            $"/api/boards/{board}/lists/{list}/cards",
            new { title = title == "201" ? new string('a', 201) : title },
            cancel);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(await browser.GetCardsAsync(board, list));
    }

    [Fact]
    public async Task A_Member_saves_a_new_title_and_description_and_the_version_goes_up()
    {
        var (browser, board, list) = await NewListAsync();
        await browser.AddCardAsync(board, list, "Above");
        var card = await browser.AddCardAsync(board, list, "Draft");
        await browser.AddCardAsync(board, list, "Below");

        var response = await browser.SaveCardAsync(
            board, card.Id, SaveCardRequest.From(card) with { Title = " Final ", Description = "Two\nlines" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var saved = await browser.GetCardAsync(board, card.Id);
        Assert.Equal("Final", saved.Title);
        Assert.Equal("Two\nlines", saved.Description);
        Assert.True(saved.Version > card.Version);
        Assert.Equal(["Above", "Final", "Below"], (await browser.GetCardsAsync(board, list)).Select(c => c.Title));
    }

    [Fact]
    public async Task A_save_that_changes_nothing_leaves_the_version_so_that_other_dialogs_stay_good()
    {
        var (browser, board, list) = await NewListAsync();
        var card = await browser.AddCardAsync(board, list);

        var response = await browser.SaveCardAsync(board, card.Id, SaveCardRequest.From(card));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(card, await browser.GetCardAsync(board, card.Id));
    }

    [Fact]
    public async Task A_save_with_another_List_moves_the_Card_to_the_bottom_of_it()
    {
        var (browser, board, toDo) = await NewListAsync();
        var done = (await browser.AddListAsync(board, "Done")).Id;
        var card = await browser.AddCardAsync(board, toDo, "Moved");
        await browser.AddCardAsync(board, toDo, "Stays");
        await browser.AddCardAsync(board, done, "First");
        await browser.AddCardAsync(board, done, "Second");

        var response = await browser.SaveCardAsync(board, card.Id, SaveCardRequest.From(card) with { ListId = done });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["Stays"], (await browser.GetCardsAsync(board, toDo)).Select(c => c.Title));
        Assert.Equal(["First", "Second", "Moved"], (await browser.GetCardsAsync(board, done)).Select(c => c.Title));
        Assert.True((await browser.GetCardAsync(board, card.Id)).Version > card.Version);
    }

    [Theory]
    [InlineData("title", "")]
    [InlineData("title", "   ")]
    [InlineData("title", null)]
    [InlineData("title", "201")]
    [InlineData("description", null)]
    [InlineData("description", "10001")]
    [InlineData("listId", null)]
    [InlineData("version", null)]
    public async Task A_save_with_an_empty_title_or_another_bad_field_is_refused_as_a_whole(string field, string? value)
    {
        var (browser, board, list) = await NewListAsync();
        var card = await browser.AddCardAsync(board, list);
        // Built from a good request, so that the one bad field is the only thing wrong with it.
        var request = JsonSerializer.SerializeToNode(
            SaveCardRequest.From(card) with { Title = "Changed", Description = "Changed" },
            JsonSerializerOptions.Web)!.AsObject();
        request[field] = value is "201" or "10001" ? new string('a', int.Parse(value)) : value;

        var response = await browser.PutAsJsonAsync($"/api/boards/{board}/cards/{card.Id}", request, cancel);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(card, await browser.GetCardAsync(board, card.Id));
    }

    [Fact]
    public async Task A_save_from_an_out_of_date_dialog_is_refused_and_changes_nothing()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (user, member) = await app.SignInNewUserAsync();
        var board = (await owner.CreateBoardAsync()).Id;
        await app.AddMemberAsync(board, user);
        var toDo = (await owner.AddListAsync(board, "To do")).Id;
        var done = (await owner.AddListAsync(board, "Done")).Id;
        var opened = await owner.AddCardAsync(board, toDo, "Original");
        await member.SaveCardAsync(board, opened.Id, SaveCardRequest.From(opened) with { Title = "The other's" });
        var theirs = await member.GetCardAsync(board, opened.Id);

        var response = await owner.SaveCardAsync(
            board, opened.Id,
            SaveCardRequest.From(opened) with { Title = "Mine", Description = "Mine", ListId = done });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("changed", await DetailOfAsync(response));
        Assert.Equal(theirs, await owner.GetCardAsync(board, opened.Id));
        Assert.Empty(await owner.GetCardsAsync(board, done));
    }

    [Fact]
    public async Task Of_saves_made_from_one_version_at_the_same_moment_only_one_is_applied()
    {
        var (browser, board, list) = await NewListAsync();

        for (var round = 0; round < 5; round++)
        {
            var card = await browser.AddCardAsync(board, list);

            var responses = await Task.WhenAll(Enumerable.Range(1, 6).Select(n => browser.SaveCardAsync(
                board, card.Id, SaveCardRequest.From(card) with { Title = $"Save {n}" })));

            var saved = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.NoContent);
            Assert.All(responses.Except([saved]), r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));
        }
    }

    [Fact]
    public async Task A_save_into_a_List_that_is_not_on_the_Board_is_refused_and_changes_nothing()
    {
        var (browser, board, list) = await NewListAsync();
        var (other, otherBoard, otherList) = await NewListAsync();
        var card = await browser.AddCardAsync(board, list);

        var response = await browser.SaveCardAsync(
            board, card.Id, SaveCardRequest.From(card) with { Title = "Changed", ListId = otherList });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("list", await DetailOfAsync(response));
        Assert.Equal(card, await browser.GetCardAsync(board, card.Id));
        Assert.Empty(await other.GetCardsAsync(otherBoard, otherList));
    }

    [Fact]
    public async Task A_non_Member_can_neither_see_nor_change_the_Cards()
    {
        var (owner, board, list) = await NewListAsync();
        var (_, stranger) = await app.SignInNewUserAsync();
        var card = await owner.AddCardAsync(board, list);

        HttpResponseMessage[] answers =
        [
            await stranger.GetAsync($"/api/boards/{board}", cancel),
            await stranger.GetAsync($"/api/boards/{board}/cards/{card.Id}", cancel),
            await stranger.PostAsJsonAsync(
                $"/api/boards/{board}/lists/{list}/cards", new AddCardRequest("Mine"), cancel),
            await stranger.SaveCardAsync(board, card.Id, SaveCardRequest.From(card) with { Title = "Mine" }),
        ];

        Assert.All(answers, answer => Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode));
        Assert.Equal([card], await owner.GetCardsAsync(board, list));
    }

    [Fact]
    public async Task A_Card_or_List_of_another_Board_cannot_be_reached_through_ones_own()
    {
        var (owner, theirs, theirList) = await NewListAsync();
        var (other, own, _) = await NewListAsync();
        var card = await owner.AddCardAsync(theirs, theirList);

        HttpResponseMessage[] answers =
        [
            await other.GetAsync($"/api/boards/{own}/cards/{card.Id}", cancel),
            await other.PostAsJsonAsync(
                $"/api/boards/{own}/lists/{theirList}/cards", new AddCardRequest("Mine"), cancel),
            await other.SaveCardAsync(own, card.Id, SaveCardRequest.From(card) with { Title = "Mine" }),
        ];

        Assert.All(answers, answer => Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode));
        Assert.Equal([card], await owner.GetCardsAsync(theirs, theirList));
    }

    private async Task<string> DetailOfAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>(cancel)).GetProperty("detail").GetString()!;

    /// <summary>A new Board with one List, owned by a new User.</summary>
    private async Task<(HttpClient Browser, Guid BoardId, Guid ListId)> NewListAsync()
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var board = await browser.CreateBoardAsync();
        var list = await browser.AddListAsync(board.Id, "To do");
        return (browser, board.Id, list.Id);
    }
}
