using System.Net;
using System.Text.Json;
using TaskBoard.Contracts.Boards;
using TaskBoard.Contracts.Cards;
using TaskBoard.Contracts.Labels;
using TaskBoard.IntegrationTests.Support;

namespace TaskBoard.IntegrationTests.Labels;

// The tests share one board, so each uses label names and cards of its own.
public class LabelTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task A_new_label_is_on_the_board_at_once_in_alphabetical_order()
    {
        using var bob = await app.SignedInAsync(SeedUsers.Bob);
        var board = await bob.ReadSeededBoardAsync();

        using var response = await CreateAsync(bob, board, "  Copy  ", LabelColor.Teal);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var labels = (await bob.ReadSeededBoardAsync()).Labels;
        Assert.Contains(labels, label => label is { Name: "Copy", Color: LabelColor.Teal });
        Assert.Equal(labels.Select(label => label.Name).Order(), labels.Select(label => label.Name));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task A_new_label_needs_a_name(string? name)
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var board = await alice.ReadSeededBoardAsync();

        using var response = await CreateAsync(alice, board, name, LabelColor.Blue);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain(
            (await alice.ReadSeededBoardAsync()).Labels,
            label => string.IsNullOrWhiteSpace(label.Name));
    }

    [Theory]
    [InlineData("Design")]
    [InlineData("dESIGN")]
    [InlineData("  design ")]
    public async Task A_second_label_of_the_same_name_is_refused_ignoring_case(string name)
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var board = await alice.ReadSeededBoardAsync();

        using var response = await CreateAsync(alice, board, name, LabelColor.Blue);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var labels = (await alice.ReadSeededBoardAsync()).Labels;
        Assert.Equal(["Design"], labels.Select(label => label.Name)
            .Where(other => other.Equals("design", StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public async Task Of_simultaneous_labels_of_one_name_only_one_is_created()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var board = await alice.ReadSeededBoardAsync();
        // Fetched once first, or the parallel requests overwrite each other's anti-forgery cookie.
        using var token = await alice.GetAsync(ApiRoutes.AntiforgeryToken);

        var responses = await Task.WhenAll(
            Enumerable.Range(1, 5).Select(_ => CreateAsync(alice, board, "Raced", LabelColor.Pink)));

        Assert.Equal(
            [HttpStatusCode.Created, .. Enumerable.Repeat(HttpStatusCode.Conflict, 4)],
            responses.Select(response => response.StatusCode).Order());
        Assert.Single((await alice.ReadSeededBoardAsync()).Labels, label => label.Name == "Raced");
    }

    [Theory]
    [InlineData("""{ "name": "Odd colour" }""")]
    [InlineData("""{ "name": "Odd colour", "color": null }""")]
    [InlineData("""{ "name": "Odd colour", "color": "Green" }""")]
    [InlineData("""{ "name": "Odd colour", "color": "#00ff00" }""")]
    [InlineData("""{ "name": "Odd colour", "color": 99 }""")]
    public async Task A_new_label_takes_only_one_of_the_five_colours(string body)
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var board = await alice.ReadSeededBoardAsync();

        using var response = await alice.PostAsync(ApiRoutes.LabelsOf(board.Id), JsonSerializer.Deserialize<JsonElement>(body));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain((await alice.ReadSeededBoardAsync()).Labels, label => label.Name == "Odd colour");
    }

    [Fact]
    public async Task A_non_member_cannot_create_a_label()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        using var carol = await app.SignedInAsync(SeedUsers.Carol);
        var board = await alice.ReadSeededBoardAsync();

        using var response = await CreateAsync(carol, board, "Carol's label", LabelColor.Blue);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain((await alice.ReadSeededBoardAsync()).Labels, label => label.Name == "Carol's label");
    }

    [Fact]
    public async Task A_rename_shows_on_every_card_with_the_label_and_changes_no_card_version()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var board = await alice.ReadSeededBoardAsync();
        var marketing = board.Labels.Single(label => label.Name == "Marketing");
        var cardIds = board.Lists.SelectMany(list => list.Cards)
            .Where(card => card.LabelIds.Contains(marketing.Id)).Select(card => card.Id).ToArray();
        Assert.NotEmpty(cardIds);
        var versions = await VersionsAsync(alice, board, cardIds);

        using var response = await RenameAsync(alice, board, marketing.Id, "  Outreach  ");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var after = await alice.ReadSeededBoardAsync();
        Assert.Equal(marketing with { Name = "Outreach" }, after.Labels.Single(label => label.Id == marketing.Id));
        Assert.Equal(
            cardIds,
            after.Lists.SelectMany(list => list.Cards)
                .Where(card => card.LabelIds.Contains(marketing.Id)).Select(card => card.Id));
        Assert.Equal(versions, await VersionsAsync(alice, board, cardIds));
    }

    [Fact]
    public async Task A_label_can_change_only_the_case_of_its_name()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var (board, label) = await CreateLabelAsync(alice, "lower");

        using var response = await RenameAsync(alice, board, label.Id, "LOWER");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("LOWER", (await alice.ReadSeededBoardAsync()).Labels.Single(l => l.Id == label.Id).Name);
    }

    [Theory]
    [InlineData(null, HttpStatusCode.BadRequest)]
    [InlineData("", HttpStatusCode.BadRequest)]
    [InlineData("   ", HttpStatusCode.BadRequest)]
    [InlineData("Research", HttpStatusCode.Conflict)]
    [InlineData(" rESEARCH ", HttpStatusCode.Conflict)]
    public async Task A_rename_to_no_name_or_to_a_taken_one_is_refused(string? name, HttpStatusCode expected)
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var board = await alice.ReadSeededBoardAsync();
        var content = board.Labels.Single(label => label.Name == "Content");

        using var response = await RenameAsync(alice, board, content.Id, name);

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal(
            "Content",
            (await alice.ReadSeededBoardAsync()).Labels.Single(label => label.Id == content.Id).Name);
    }

    [Fact]
    public async Task A_non_member_cannot_rename_a_label()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        using var carol = await app.SignedInAsync(SeedUsers.Carol);
        var (board, label) = await CreateLabelAsync(alice, "Members only");

        using var response = await RenameAsync(carol, board, label.Id, "Carol was here");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains(label, (await alice.ReadSeededBoardAsync()).Labels);
    }

    [Fact]
    public async Task A_label_of_another_board_cannot_be_renamed_through_this_one()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var board = await alice.ReadSeededBoardAsync();
        var other = await alice.ReadBoardAsync(await alice.NewBoardAsync("Elsewhere"));

        using var response = await RenameAsync(alice, board, other.Labels[0].Id, "Taken over");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var labels = (await alice.GetJsonAsync<BoardDetails>(ApiRoutes.BoardById(other.Id)))!.Labels;
        Assert.DoesNotContain(labels, label => label.Name == "Taken over");
    }

    [Fact]
    public async Task A_label_cannot_be_removed_from_its_board()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var (board, label) = await CreateLabelAsync(alice, "For good");

        using var response = await alice.SendAsync(HttpMethod.Delete, ApiRoutes.LabelById(board.Id, label.Id));

        Assert.False(response.IsSuccessStatusCode);
        Assert.Contains(label, (await alice.ReadSeededBoardAsync()).Labels);
    }

    private static Task<HttpResponseMessage> RenameAsync(Browser member, BoardDetails board, Guid labelId, string? name) =>
        member.SendAsync(HttpMethod.Put, ApiRoutes.LabelById(board.Id, labelId), new RenameLabelRequest(name!));

    private static async Task<(BoardDetails Board, LabelDetails Label)> CreateLabelAsync(Browser member, string name)
    {
        using var response = await CreateAsync(member, await member.ReadSeededBoardAsync(), name, LabelColor.Blue);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var board = await member.ReadSeededBoardAsync();
        return (board, board.Labels.Single(label => label.Name == name));
    }

    private static async Task<int[]> VersionsAsync(Browser member, BoardDetails board, Guid[] cardIds)
    {
        var versions = new List<int>();
        foreach (var cardId in cardIds)
        {
            versions.Add((await member.OpenAsync(board.Id, cardId)).Version);
        }

        return [.. versions];
    }

    [Fact]
    public async Task Saving_puts_labels_on_a_card_and_takes_them_off_keeping_the_order_they_were_added()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var (board, opened) = await alice.AddCardToSeededBoardAsync("Labelled");
        var (research, content, design) = (LabelId(board, "Research"), LabelId(board, "Content"), LabelId(board, "Design"));

        // Naming one twice puts it on once.
        var first = await SaveLabelsAsync(alice, board, opened, research, content, research);
        var second = await SaveLabelsAsync(alice, board, first, content, design);

        Assert.Equal([research, content], first.LabelIds);
        Assert.Equal([content, design], second.LabelIds);
        Assert.Equal([opened.Version + 1, opened.Version + 2], [first.Version, second.Version]);
        var onBoard =
            (await alice.ReadSeededBoardAsync()).Lists.SelectMany(list => list.Cards).Single(card => card.Id == opened.Id);
        Assert.Equal([content, design], onBoard.LabelIds);
        Assert.Equal(second.Version, (await SaveLabelsAsync(alice, board, second, content, design)).Version);
    }

    [Fact]
    public async Task A_change_of_labels_by_someone_else_refuses_an_older_save()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        using var bob = await app.SignedInAsync(SeedUsers.Bob);
        var (board, opened) = await alice.AddCardToSeededBoardAsync("Contested labels");
        var bobs = await SaveLabelsAsync(bob, board, opened, LabelId(board, "Design"));
        var stale = opened.ToSaveRequest();
        stale.Title = "Alice was here";

        using var response = await alice.SaveAsync(board.Id, opened.Id, stale);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var stored = await alice.OpenAsync(board.Id, opened.Id);
        Assert.Equal("Contested labels", stored.Title);
        Assert.Equal(bobs.LabelIds, stored.LabelIds);
    }

    [Fact]
    public async Task A_save_naming_a_label_that_is_not_on_the_board_changes_nothing()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var (board, opened) = await alice.AddCardToSeededBoardAsync("Own labels only");
        var other = await alice.ReadBoardAsync(await alice.NewBoardAsync("Other labels"));

        foreach (var foreign in new[] { other.Labels[0].Id, Guid.NewGuid() })
        {
            var request = opened.ToSaveRequest();
            request.Title = "Must not be stored";
            request.LabelIds = [LabelId(board, "Design"), foreign];
            using var response = await alice.SaveAsync(board.Id, opened.Id, request);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        var stored = await alice.OpenAsync(board.Id, opened.Id);
        Assert.Equal(("Own labels only", opened.Version), (stored.Title, stored.Version));
        Assert.Empty(stored.LabelIds);
    }

    private static Guid LabelId(BoardDetails board, string name) => board.Labels.Single(label => label.Name == name).Id;

    /// <summary>Saves the card as it was opened, but with these labels, and opens it again.</summary>
    private static async Task<CardDetails> SaveLabelsAsync(
        Browser member, BoardDetails board, CardDetails card, params Guid[] labelIds)
    {
        var request = card.ToSaveRequest();
        request.LabelIds = labelIds;
        using var response = await member.SaveAsync(board.Id, card.Id, request);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        return await member.OpenAsync(board.Id, card.Id);
    }

    private static Task<HttpResponseMessage> CreateAsync(Browser member, BoardDetails board, string? name, LabelColor? color) =>
        member.PostAsync(ApiRoutes.LabelsOf(board.Id), new CreateLabelRequest(name!, color));
}
