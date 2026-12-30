using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using TaskBoard.Api.Tests.Infrastructure;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Api.Tests;

public sealed class LabelTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private readonly CancellationToken cancel = TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_new_Board_starts_with_the_five_Labels_of_the_design()
    {
        var (_, browser) = await app.SignInNewUserAsync();

        var board = await browser.CreateBoardAsync();
        var other = await browser.CreateBoardAsync();

        var labels = await browser.GetLabelsAsync(board.Id);
        Assert.Equal(
            [
                ("Content", LabelColor.Purple),
                ("Design", LabelColor.Orange),
                ("Development", LabelColor.Blue),
                ("Marketing", LabelColor.Pink),
                ("Research", LabelColor.Teal),
            ],
            labels.Select(label => (label.Name, label.Color)));
        Assert.Empty((await browser.GetLabelsAsync(other.Id)).Select(l => l.Id).Intersect(labels.Select(l => l.Id)));
    }

    [Fact]
    public async Task A_Member_adds_a_Label_with_a_name_and_one_of_the_colours()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (user, member) = await app.SignInNewUserAsync();
        var board = (await owner.CreateBoardAsync()).Id;
        await app.AddMemberAsync(board, user);

        var response = await member.PostAsJsonAsync(
            $"/api/boards/{board}/labels", new AddLabelRequest("  Legal ", LabelColor.Pink), cancel);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var added = (await response.Content.ReadFromJsonAsync<LabelDto>(cancel))!;
        Assert.Equal(("Legal", LabelColor.Pink), (added.Name, added.Color));
        var labels = await owner.GetLabelsAsync(board);
        Assert.Equal(["Content", "Design", "Development", "Legal", "Marketing", "Research"], labels.Select(l => l.Name));
        Assert.Contains(added, labels);
    }

    [Theory]
    [InlineData("name", "\"\"")]
    [InlineData("name", "\"   \"")]
    [InlineData("name", "null")]
    [InlineData("name", "\"123456789012345678901234567890123456789012345678901\"")]
    [InlineData("color", "5")]
    [InlineData("color", "-1")]
    [InlineData("color", "\"#ff0000\"")]
    [InlineData("color", "null")]
    public async Task A_Label_without_a_name_or_with_another_colour_is_not_added(string field, string json)
    {
        var (browser, board) = await NewBoardAsync();
        var request = new JsonObject { ["name"] = "Legal", ["color"] = 0, [field] = JsonNode.Parse(json) };

        var response = await browser.PostAsJsonAsync($"/api/boards/{board}/labels", request, cancel);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(5, (await browser.GetLabelsAsync(board)).Count);
    }

    [Theory]
    [InlineData("Design")]
    [InlineData(" dESIGN ")]
    public async Task A_Label_cannot_be_added_with_the_name_of_another_ignoring_case(string name)
    {
        var (browser, board) = await NewBoardAsync();

        var response = await browser.PostAsJsonAsync(
            $"/api/boards/{board}/labels", new AddLabelRequest(name, LabelColor.Teal), cancel);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("already has a label", await response.Content.ReadAsStringAsync(cancel));
        Assert.Equal(5, (await browser.GetLabelsAsync(board)).Count);
    }

    [Fact]
    public async Task Of_two_Labels_added_with_one_name_at_the_same_moment_only_one_is_kept()
    {
        var (browser, board) = await NewBoardAsync();

        for (var round = 0; round < 5; round++)
        {
            var responses = await Task.WhenAll(Enumerable.Range(1, 6).Select(_ => browser.PostAsJsonAsync(
                $"/api/boards/{board}/labels", new AddLabelRequest($"Round {round}", LabelColor.Blue), cancel)));

            var added = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
            Assert.All(responses.Except([added]), r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));
        }
    }

    [Theory]
    [InlineData(" Legal ", "Legal")]
    [InlineData("dESIGN", "dESIGN")] // Its own name in other letters is not another Label's.
    public async Task A_Member_renames_a_Label(string name, string expected)
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (user, member) = await app.SignInNewUserAsync();
        var board = (await owner.CreateBoardAsync()).Id;
        await app.AddMemberAsync(board, user);
        var design = (await owner.GetLabelsAsync(board)).Single(l => l.Name == "Design");

        var response = await member.RenameLabelAsync(board, design.Id, name);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(design with { Name = expected }, (await owner.GetLabelsAsync(board)).Single(l => l.Id == design.Id));
    }

    [Theory]
    [InlineData("", HttpStatusCode.BadRequest)]
    [InlineData("   ", HttpStatusCode.BadRequest)]
    [InlineData(null, HttpStatusCode.BadRequest)]
    [InlineData("123456789012345678901234567890123456789012345678901", HttpStatusCode.BadRequest)]
    [InlineData("content", HttpStatusCode.Conflict)]
    [InlineData(" Research", HttpStatusCode.Conflict)]
    public async Task A_Label_is_not_renamed_to_no_name_or_to_that_of_another(string? name, HttpStatusCode status)
    {
        var (browser, board) = await NewBoardAsync();
        var before = await browser.GetLabelsAsync(board);

        var response = await browser.RenameLabelAsync(board, before.Single(l => l.Name == "Design").Id, name!);

        Assert.Equal(status, response.StatusCode);
        Assert.Equal(before, await browser.GetLabelsAsync(board));
    }

    [Fact]
    public async Task A_Label_of_another_Board_cannot_be_renamed_through_this_one()
    {
        var (browser, board) = await NewBoardAsync();
        var (other, otherBoard) = await NewBoardAsync();
        var theirs = await other.GetLabelsAsync(otherBoard);

        var response = await browser.RenameLabelAsync(board, theirs[0].Id, "Mine");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(theirs, await other.GetLabelsAsync(otherBoard));
    }

    [Fact]
    public async Task A_non_Member_cannot_see_or_change_the_Labels()
    {
        var (browser, board) = await NewBoardAsync();
        var (stranger, _) = await NewBoardAsync();
        var labels = await browser.GetLabelsAsync(board);

        var seen = await stranger.GetAsync($"/api/boards/{board}", cancel);
        var added = await stranger.PostAsJsonAsync(
            $"/api/boards/{board}/labels", new AddLabelRequest("Mine", LabelColor.Blue), cancel);
        var renamed = await stranger.RenameLabelAsync(board, labels[0].Id, "Mine");

        Assert.All(
            new[] { seen, added, renamed }, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
        Assert.Equal(labels, await browser.GetLabelsAsync(board));
    }

    [Fact]
    public async Task A_Card_has_its_Labels_in_the_order_they_were_put_on_it_and_each_change_raises_its_version()
    {
        var (browser, board, card) = await NewCardAsync();
        var labels = await LabelIdsAsync(browser, board);
        Assert.Empty(card.LabelIds);

        var one = await SaveLabelsAsync(browser, board, card, labels["Research"]);
        var two = await SaveLabelsAsync(browser, board, one, labels["Research"], labels["Content"]);
        var three = await SaveLabelsAsync(
            browser, board, two, labels["Research"], labels["Content"], labels["Design"]);
        var without = await SaveLabelsAsync(browser, board, three, labels["Research"], labels["Design"]);
        var again = await SaveLabelsAsync(
            browser, board, without, labels["Research"], labels["Design"], labels["Content"]);
        var none = await SaveLabelsAsync(browser, board, again);

        Assert.Equal([labels["Research"]], one.LabelIds);
        Assert.Equal([labels["Research"], labels["Content"]], two.LabelIds);
        Assert.Equal([labels["Research"], labels["Content"], labels["Design"]], three.LabelIds);
        Assert.Equal([labels["Research"], labels["Design"]], without.LabelIds);
        Assert.Equal([labels["Research"], labels["Design"], labels["Content"]], again.LabelIds);
        Assert.Empty(none.LabelIds);
        int[] versions = [card.Version, one.Version, two.Version, three.Version, without.Version, again.Version, none.Version];
        Assert.Equal(versions.Distinct().Order(), versions);
    }

    [Fact]
    public async Task The_open_Board_has_each_Cards_Labels_and_saving_the_same_ones_again_leaves_the_version()
    {
        var (browser, board, card) = await NewCardAsync();
        var labels = await LabelIdsAsync(browser, board);
        var saved = await SaveLabelsAsync(browser, board, card, labels["Marketing"], labels["Content"]);

        var again = await SaveLabelsAsync(browser, board, saved, labels["Marketing"], labels["Content"]);

        Assert.Equal(saved.Version, again.Version);
        var onBoard = Assert.Single(await browser.GetCardsAsync(board, card.ListId));
        Assert.Equal([labels["Marketing"], labels["Content"]], onBoard.LabelIds);
    }

    [Fact]
    public async Task A_Card_cannot_get_a_Label_of_another_Board_and_nothing_of_that_save_is_applied()
    {
        var (browser, board, card) = await NewCardAsync();
        var (other, otherBoard) = await NewBoardAsync();
        var mine = await LabelIdsAsync(browser, board);
        var theirs = await LabelIdsAsync(other, otherBoard);

        var response = await browser.SaveCardAsync(board, card.Id, SaveCardRequest.From(card) with
        {
            Title = "Changed",
            LabelIds = [mine["Design"], theirs["Design"]],
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var after = await browser.GetCardAsync(board, card.Id);
        Assert.Equal((card.Title, card.Version), (after.Title, after.Version));
        Assert.Empty(after.LabelIds);
    }

    [Fact]
    public async Task Renaming_a_Label_shows_on_every_Card_with_it_and_changes_no_Cards_version()
    {
        var (browser, board, first) = await NewCardAsync();
        var second = await browser.AddCardAsync(board, first.ListId);
        var design = (await LabelIdsAsync(browser, board))["Design"];
        first = await SaveLabelsAsync(browser, board, first, design);
        second = await SaveLabelsAsync(browser, board, second, design);

        await browser.RenameLabelAsync(board, design, "Looks");

        var open = (await browser.GetFromJsonAsync<BoardDto>($"/api/boards/{board}", cancel))!;
        Assert.Equal(
            ["Looks", "Looks"],
            open.Cards.Select(c => open.Labels.Single(l => l.Id == Assert.Single(c.LabelIds)).Name));
        Assert.Equal([first.Version, second.Version], open.Cards.Select(c => c.Version));
    }

    [Fact]
    public async Task Of_saves_putting_a_Label_on_at_the_same_moment_only_one_is_applied()
    {
        var (browser, board, card) = await NewCardAsync();
        var design = (await LabelIdsAsync(browser, board))["Design"];

        for (var round = 0; round < 5; round++)
        {
            var opened = await browser.AddCardAsync(board, card.ListId);

            var responses = await Task.WhenAll(Enumerable.Range(1, 6).Select(_ => browser.SaveCardAsync(
                board, opened.Id, SaveCardRequest.From(opened) with { LabelIds = [design] })));

            var saved = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.NoContent);
            Assert.All(responses.Except([saved]), r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));
        }
    }

    private async Task<(HttpClient Browser, Guid Board, CardDto Card)> NewCardAsync()
    {
        var (browser, board) = await NewBoardAsync();
        var list = await browser.AddListAsync(board);
        return (browser, board, await browser.AddCardAsync(board, list.Id));
    }

    private static async Task<Dictionary<string, Guid>> LabelIdsAsync(HttpClient browser, Guid board) =>
        (await browser.GetLabelsAsync(board)).ToDictionary(label => label.Name, label => label.Id);

    /// <summary>Saves the card dialog with these Labels on the Card, and reads the Card again.</summary>
    private static async Task<CardDto> SaveLabelsAsync(
        HttpClient browser, Guid board, CardDto card, params Guid[] labelIds)
    {
        var response = await browser.SaveCardAsync(
            board, card.Id, SaveCardRequest.From(card) with { LabelIds = labelIds });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        return await browser.GetCardAsync(board, card.Id);
    }

    private async Task<(HttpClient Browser, Guid Board)> NewBoardAsync()
    {
        var (_, browser) = await app.SignInNewUserAsync();
        return (browser, (await browser.CreateBoardAsync()).Id);
    }
}
