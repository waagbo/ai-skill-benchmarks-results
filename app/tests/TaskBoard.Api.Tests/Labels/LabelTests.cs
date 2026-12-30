using System.Net;
using TaskBoard.Api.Tests.Support;
using TaskBoard.Contracts.Boards;
using TaskBoard.Domain;

namespace TaskBoard.Api.Tests.Labels;

public sealed class LabelTests(AppFixture app) : IClassFixture<AppFixture>
{
    private static readonly string[] Reference = ["Content", "Design", "Development", "Marketing", "Research"];

    [Fact]
    public async Task An_added_label_is_on_the_board_and_may_share_a_colour()
    {
        var (alice, board) = await NewBoardAsync();

        var response = await AddAsync(alice, board, "  Bug ", LabelColour.Purple);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var labels = (await alice.BoardAsync(board.Id)).Labels;
        Assert.Equal(["Bug", .. Reference], labels.Select(l => l.Name));
        Assert.Equal(LabelColour.Purple, labels.Single(l => l.Name == "Bug").Colour);
        Assert.Equal(LabelColour.Purple, labels.Single(l => l.Name == "Content").Colour);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx")]
    public async Task A_label_needs_a_name_within_the_limit(string? name)
    {
        var (alice, board) = await NewBoardAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await AddAsync(alice, board, name, LabelColour.Teal)).StatusCode);
        Assert.Equal(Reference, await NamesAsync(alice, board));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(7)]
    [InlineData("Green")]
    [InlineData("#ff0000")]
    public async Task A_label_takes_only_a_reference_colour(object? colour)
    {
        var (alice, board) = await NewBoardAsync();

        var response = await alice.PostAsync($"/api/boards/{board.Id}/labels", new { name = "Bug", colour });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(Reference, await NamesAsync(alice, board));
    }

    [Fact]
    public async Task Label_names_are_unique_within_a_board_whatever_their_case()
    {
        var (alice, board) = await NewBoardAsync();
        var (_, other) = await NewBoardAsync();

        var response = await AddAsync(alice, board, " deSIGN ", LabelColour.Teal);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(Reference, await NamesAsync(alice, board));
        Assert.Equal(HttpStatusCode.Created, (await AddAsync(alice, board, "Bug", LabelColour.Teal)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await AddAsync(alice, other, "Bug", LabelColour.Teal)).StatusCode);
    }

    [Fact]
    public async Task A_renamed_label_shows_on_every_card_with_it()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var board = await alice.SeededBoardAsync();
        var content = board.Labels.Single(l => l.Name == "Content");

        var response = await RenameAsync(alice, board, content.Id, " Writing ");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var after = await alice.SeededBoardAsync();
        Assert.Equal(new LabelDto(content.Id, "Writing", content.Colour), after.Labels.Single(l => l.Id == content.Id));
        Assert.Equal(
            ["Write the redirect map", "Collect customer quotes", "Move the blog to the new CMS"],
            after.Lists.SelectMany(l => l.Cards).Where(c => c.LabelIds.Contains(content.Id)).Select(c => c.Title));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx")]
    public async Task A_label_is_not_renamed_to_a_missing_or_too_long_name(string? name)
    {
        var (alice, board) = await NewBoardAsync();

        var response = await RenameAsync(alice, board, board.Labels[0].Id, name);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(Reference, await NamesAsync(alice, board));
    }

    [Fact]
    public async Task A_label_is_not_renamed_to_the_name_of_another_but_may_change_its_case()
    {
        var (alice, board) = await NewBoardAsync();
        var content = board.Labels[0].Id;

        Assert.Equal(HttpStatusCode.Conflict, (await RenameAsync(alice, board, content, "DESIGN")).StatusCode);
        Assert.Equal(Reference, await NamesAsync(alice, board));
        Assert.Equal(HttpStatusCode.NoContent, (await RenameAsync(alice, board, content, "CONTENT")).StatusCode);
        Assert.Equal(["CONTENT", .. Reference[1..]], await NamesAsync(alice, board));
    }

    [Fact]
    public async Task A_label_is_only_reachable_by_members_through_its_own_board()
    {
        var (alice, board) = await NewBoardAsync();
        var (_, other) = await NewBoardAsync();
        var carol = await app.SignInAsync(Seed.Carol);
        var label = board.Labels[0].Id;

        Assert.Equal(HttpStatusCode.NotFound, (await AddAsync(carol, board, "Bug", LabelColour.Teal)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await RenameAsync(carol, board, label, "Bug")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await RenameAsync(alice, other, label, "Bug")).StatusCode);
        Assert.Equal(Reference, await NamesAsync(alice, board));
    }

    [Fact]
    public async Task Labels_cannot_be_removed()
    {
        var (alice, board) = await NewBoardAsync();

        var response = await alice.DeleteAsync($"/api/boards/{board.Id}/labels/{board.Labels[0].Id}");

        Assert.False(response.IsSuccessStatusCode);
        Assert.Equal(Reference, await NamesAsync(alice, board));
    }

    private static Task<HttpResponseMessage> RenameAsync(ApiSession session, BoardDetails board, Guid labelId, string? name) =>
        session.PutAsync($"/api/boards/{board.Id}/labels/{labelId}", new RenameLabelRequest(name));

    private static async Task<IEnumerable<string>> NamesAsync(ApiSession session, BoardDetails board) =>
        (await session.BoardAsync(board.Id)).Labels.Select(l => l.Name);

    private async Task<(ApiSession Session, BoardDetails Board)> NewBoardAsync()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        return (alice, await alice.CreateBoardAsync($"Board {Guid.NewGuid():N}"));
    }

    private static Task<HttpResponseMessage> AddAsync(ApiSession session, BoardDetails board, string? name, LabelColour? colour) =>
        session.PostAsync($"/api/boards/{board.Id}/labels", new AddLabelRequest(name, colour));
}
