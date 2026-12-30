using System.Net;
using TaskBoard.Shared.Api;
using TaskBoard.Shared.Rules;
using static TaskBoard.Api.Tests.BoardSteps;

namespace TaskBoard.Api.Tests;

/// <summary>Creating and renaming the labels of a board.</summary>
public class LabelTests(TaskBoardApp app)
{
    private const string Taken = "This board already has a label with this name.";

    [Fact]
    public async Task A_member_creates_and_renames_labels_which_the_cards_dialog_offers_by_name()
    {
        var (owner, board, card) = await CardAsync();
        using var _ = owner;
        using var member = await app.JoinAsync(board);
        var id = Guid.NewGuid();

        var created = await ChangeAsync(member, HttpMethod.Post, ApiRoutes.Labels(board),
            new NewLabelRequest(id, "  Bugs ", LabelColor.Pink));
        // Sent again, as after a lost answer: the same label.
        var again = await ChangeAsync(member, HttpMethod.Post, ApiRoutes.Labels(board),
            new NewLabelRequest(id, "  Bugs ", LabelColor.Pink));

        Assert.Equal((HttpStatusCode.Created, HttpStatusCode.Created), (created.StatusCode, again.StatusCode));
        Assert.Equal(
            ["Bugs Pink", "Content Purple", "Design Orange", "Development Blue", "Marketing Pink", "Research Teal"],
            await OfferedAsync(member, board, card));

        var renamed = await RenameAsync(member, board, id, " Zebra ");

        Assert.Equal(HttpStatusCode.NoContent, renamed.StatusCode);
        Assert.Equal("Zebra Pink", (await OfferedAsync(owner, board, card))[^1]);
    }

    [Fact]
    public async Task A_name_is_used_once_on_each_board_whatever_its_case()
    {
        var (user, board, card) = await CardAsync();
        using var _ = user;
        var design = await LabelAsync(user, board, card, "Design");

        var created = await CreateAsync(user, board, " design ", LabelColor.Teal);
        var renamed = await RenameAsync(user, board, design, "CONTENT");

        Assert.Equal((HttpStatusCode.Conflict, Taken), (created.StatusCode, await ReasonAsync(created)));
        Assert.Equal((HttpStatusCode.Conflict, Taken), (renamed.StatusCode, await ReasonAsync(renamed)));
        Assert.Equal(5, (await OfferedAsync(user, board, card)).Length);
        // Its own name in other letters is no other label's, and another board has its own names.
        Assert.Equal(HttpStatusCode.NoContent, (await RenameAsync(user, board, design, "DESIGN")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await CreateAsync(user, board, "Only here", LabelColor.Teal)).StatusCode);
        var other = await NewBoardAsync(user);
        Assert.Equal(HttpStatusCode.Created, (await CreateAsync(user, other, "Only here", LabelColor.Teal)).StatusCode);
    }

    [Fact]
    public async Task Of_labels_created_with_one_name_at_the_same_time_one_is_made()
    {
        var (user, board, card) = await CardAsync();
        using var _ = user;
        var token = await user.TokenAsync();

        var answers = await Task.WhenAll(Enumerable.Range(1, 8).Select(_ => user.SendAsync(
            HttpMethod.Post, ApiRoutes.Labels(board),
            new NewLabelRequest(Guid.NewGuid(), "Bugs", LabelColor.Blue), token)));

        Assert.Equal(1, answers.Count(answer => answer.StatusCode == HttpStatusCode.Created));
        Assert.Equal(7, answers.Count(answer => answer.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Of_labels_renamed_to_one_name_at_the_same_time_one_takes_it()
    {
        var (user, board, card) = await CardAsync();
        using var _ = user;
        var token = await user.TokenAsync();
        var labels = (await user.ReadAsync<CardDetails>(ApiRoutes.Card(board, card))).Labels;

        var answers = await Task.WhenAll(labels.Select(label => user.SendAsync(
            HttpMethod.Put, ApiRoutes.Label(board, label.Id), new NameRequest("Bugs"), token)));

        Assert.Equal(1, answers.Count(answer => answer.StatusCode == HttpStatusCode.NoContent));
        Assert.Equal(labels.Length - 1, answers.Count(answer => answer.StatusCode == HttpStatusCode.Conflict));
        Assert.Single(await OfferedAsync(user, board, card), label => label.StartsWith("Bugs "));
    }

    [Theory]
    [InlineData("   ", "Enter a name.")]
    [InlineData(null, "Enter a name.")]
    [InlineData("a\0b", "The name has a character that cannot be stored.")]
    [InlineData("201", "A name can have at most 200 characters.")]
    public async Task A_name_that_cannot_be_stored_is_refused(string? name, string reason)
    {
        var (user, board, card) = await CardAsync();
        using var _ = user;
        var design = await LabelAsync(user, board, card, "Design");
        name = name == "201" ? new string('x', 201) : name;
        var before = await OfferedAsync(user, board, card);

        var created = await CreateAsync(user, board, name, LabelColor.Teal);
        var renamed = await RenameAsync(user, board, design, name);

        Assert.Equal((HttpStatusCode.BadRequest, reason), (created.StatusCode, await ReasonAsync(created)));
        Assert.Equal((HttpStatusCode.BadRequest, reason), (renamed.StatusCode, await ReasonAsync(renamed)));
        Assert.Equal(before, await OfferedAsync(user, board, card));
        Assert.Equal(HttpStatusCode.NoContent, (await RenameAsync(user, board, design, new string('x', 200))).StatusCode);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(-1)]
    [InlineData(null)]
    public async Task A_label_has_one_of_the_five_colours(int? color)
    {
        var (user, board, card) = await CardAsync();
        using var _ = user;

        var refused = await CreateAsync(user, board, "Bugs", (LabelColor?)color);

        Assert.Equal(
            (HttpStatusCode.BadRequest, "Choose one of the five colours."),
            (refused.StatusCode, await ReasonAsync(refused)));
        Assert.Equal(5, (await OfferedAsync(user, board, card)).Length);
    }

    [Fact]
    public async Task Only_a_member_reaches_a_label_and_only_through_its_own_board()
    {
        var (user, board, card) = await CardAsync();
        using var _ = user;
        var (stranger, theirBoard, theirCard) = await CardAsync();
        using var __ = stranger;
        var design = await LabelAsync(user, board, card, "Design");
        var theirs = await LabelAsync(stranger, theirBoard, theirCard, "Design");

        var createdByStranger = await CreateAsync(stranger, board, "Bugs", LabelColor.Blue);
        var renamedByStranger = await RenameAsync(stranger, board, design, "Mine");
        var renamedTheirs = await RenameAsync(user, board, theirs, "Mine");
        var renamedUnknown = await RenameAsync(user, board, Guid.NewGuid(), "Mine");
        // The id of a label that is not this board's cannot be taken for a new one.
        var taken = await ChangeAsync(user, HttpMethod.Post, ApiRoutes.Labels(board),
            new NewLabelRequest(theirs, "Bugs", LabelColor.Blue));

        Assert.All(
            [createdByStranger, renamedByStranger, renamedTheirs, renamedUnknown],
            answer => Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode));
        Assert.Equal(HttpStatusCode.Conflict, taken.StatusCode);
        Assert.Contains("Design Orange", await OfferedAsync(user, board, card));
        Assert.Contains("Design Orange", await OfferedAsync(stranger, theirBoard, theirCard));
        Assert.Equal(5, (await OfferedAsync(user, board, card)).Length);
    }

    private async Task<(Browser User, Guid Board, Guid Card)> CardAsync()
    {
        var user = await app.SignInNewUserAsync();
        var board = await NewBoardAsync(user);
        var list = await NewListAsync(user, board, "To do");
        return (user, board, await NewCardAsync(user, board, list, "A card"));
    }

    private static async Task<string[]> OfferedAsync(Browser user, Guid board, Guid card) =>
    [
        .. (await user.ReadAsync<CardDetails>(ApiRoutes.Card(board, card))).Labels
            .Select(label => $"{label.Name} {label.Color}"),
    ];

    private static async Task<Guid> LabelAsync(Browser user, Guid board, Guid card, string name) =>
        (await user.ReadAsync<CardDetails>(ApiRoutes.Card(board, card))).Labels.Single(label => label.Name == name).Id;

    private static Task<HttpResponseMessage> CreateAsync(Browser user, Guid board, string? name, LabelColor? color) =>
        ChangeAsync(user, HttpMethod.Post, ApiRoutes.Labels(board), new NewLabelRequest(Guid.NewGuid(), name, color));

    private static Task<HttpResponseMessage> RenameAsync(Browser user, Guid board, Guid label, string? name) =>
        ChangeAsync(user, HttpMethod.Put, ApiRoutes.Label(board, label), new NameRequest(name));
}
