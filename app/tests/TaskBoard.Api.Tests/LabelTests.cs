using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts;
using TaskBoard.Rules;

namespace TaskBoard.Api.Tests;

public sealed class LabelTests(AppFactory app)
{
    private static readonly (string, LabelColour)[] StartingLabels =
    [
        ("Content", LabelColour.Purple),
        ("Design", LabelColour.Amber),
        ("Development", LabelColour.Blue),
        ("Marketing", LabelColour.Pink),
        ("Research", LabelColour.Teal),
    ];

    private const string Taken = "This Board already has a Label with that name.";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_new_Board_starts_with_the_five_Labels_of_the_design()
    {
        var client = await app.SignedInClientAsync("alice@example.test");
        var board = await client.CreateBoardAsync();

        var labels = (await client.GetBoardAsync(board.Id)).Labels;

        Assert.Equal(StartingLabels, labels.Select(label => (label.Name, label.Colour)));
    }

    [Fact]
    public async Task An_added_Label_has_its_name_trimmed_and_its_colour_and_stands_in_name_order()
    {
        var (client, board) = await NewBoardAsync();

        var response = await client.PostLabelAsync(board, "  Legal ", LabelColour.Amber);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var added = (await response.Content.ReadFromJsonAsync<LabelView>(Ct))!;
        var labels = (await client.GetBoardAsync(board)).Labels;
        Assert.Equal(
            ["Content", "Design", "Development", "Legal", "Marketing", "Research"], labels.Select(label => label.Name));
        Assert.Equal(added, labels[3]);
        Assert.Equal(("Legal", LabelColour.Amber), (added.Name, added.Colour));
    }

    [Theory]
    [InlineData("Design")]
    [InlineData("  dESIGN ")]
    public async Task A_name_already_used_on_the_Board_is_refused_whatever_its_case(string name)
    {
        var (client, board) = await NewBoardAsync();

        var response = await client.PostLabelAsync(board, name);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(Taken, await response.DetailAsync());
        Assert.Equal(5, (await client.GetBoardAsync(board)).Labels.Count);
    }

    [Fact]
    public async Task Another_Board_may_use_the_same_name()
    {
        var (client, board) = await NewBoardAsync();
        var (_, other) = await NewBoardAsync();
        await client.AddLabelAsync(board, "Legal");

        var response = await client.PostLabelAsync(other, "Legal");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData(201)]
    public async Task A_name_that_is_empty_or_too_long_is_refused(object? nameOrLength)
    {
        var name = nameOrLength is int length ? new string('a', length) : (string?)nameOrLength;
        var (client, board) = await NewBoardAsync();

        var response = await client.PostLabelAsync(board, name);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(Names.Problem(name), await response.DetailAsync());
        Assert.Equal(5, (await client.GetBoardAsync(board)).Labels.Count);
    }

    [Fact]
    public async Task A_colour_that_is_not_one_of_the_five_is_refused()
    {
        var (client, board) = await NewBoardAsync();

        var response = await client.PostLabelAsync(board, "Legal", (LabelColour)5);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(5, (await client.GetBoardAsync(board)).Labels.Count);
    }

    [Fact]
    public async Task A_renamed_Label_keeps_its_colour_and_has_its_new_name()
    {
        var (client, board) = await NewBoardAsync();
        var design = await LabelAsync(client, board, "Design");

        var response = await client.RenameLabelAsync(board, design.Id, "  Visual design ");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var renamed = (await client.GetBoardAsync(board)).Labels.Single(label => label.Id == design.Id);
        Assert.Equal(("Visual design", LabelColour.Amber), (renamed.Name, renamed.Colour));
    }

    [Fact]
    public async Task A_Label_may_be_renamed_to_its_own_name_in_another_case()
    {
        var (client, board) = await NewBoardAsync();
        var design = await LabelAsync(client, board, "Design");

        var response = await client.RenameLabelAsync(board, design.Id, "DESIGN");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("DESIGN", (await client.GetBoardAsync(board)).Labels.Single(label => label.Id == design.Id).Name);
    }

    [Theory]
    [InlineData("content", HttpStatusCode.Conflict)]
    [InlineData("  ", HttpStatusCode.BadRequest)]
    [InlineData(null, HttpStatusCode.BadRequest)]
    public async Task A_rename_to_a_taken_or_empty_name_is_refused(string? name, HttpStatusCode status)
    {
        var (client, board) = await NewBoardAsync();
        var design = await LabelAsync(client, board, "Design");

        var response = await client.RenameLabelAsync(board, design.Id, name);

        Assert.Equal(status, response.StatusCode);
        Assert.Equal(StartingLabels, await NamesAndColoursAsync(client, board));
    }

    [Fact]
    public async Task A_Label_is_not_reached_through_another_Board_or_by_a_non_Member()
    {
        var (client, board) = await NewBoardAsync();
        var (_, other) = await NewBoardAsync();
        var design = await LabelAsync(client, board, "Design");
        var stranger = await app.SignedInClientAsync("carol@example.test");

        var throughOtherBoard = await client.RenameLabelAsync(other, design.Id, "Taken over");
        var renamedByStranger = await stranger.RenameLabelAsync(board, design.Id, "Taken over");
        var addedByStranger = await stranger.PostLabelAsync(board, "Taken over");

        foreach (var response in new[] { throughOtherBoard, renamedByStranger, addedByStranger })
        {
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        Assert.Equal(StartingLabels, await NamesAndColoursAsync(client, board));
        Assert.Equal(StartingLabels, await NamesAndColoursAsync(client, other));
    }

    [Fact]
    public async Task A_Card_shows_its_Labels_in_the_order_they_were_put_on()
    {
        var (client, board, card) = await NewCardAsync();
        var research = await LabelAsync(client, board, "Research");
        var content = await LabelAsync(client, board, "Content");

        var response = await client.PutCardAsync(board, card with { LabelIds = [research.Id, content.Id] });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["Research", "Content"], await client.CardLabelNamesAsync(board, card.Id));
        Assert.Equal([research.Id, content.Id], (await client.GetCardAsync(board, card.Id)).LabelIds);
    }

    [Fact]
    public async Task A_Label_taken_off_and_put_on_again_goes_last()
    {
        var (client, board, card) = await NewCardAsync();
        var content = await LabelAsync(client, board, "Content");
        var design = await LabelAsync(client, board, "Design");
        var research = await LabelAsync(client, board, "Research");
        await SaveLabelsAsync(client, board, card.Id, content.Id, design.Id, research.Id);

        await SaveLabelsAsync(client, board, card.Id, design.Id, research.Id);
        Assert.Equal(["Design", "Research"], await client.CardLabelNamesAsync(board, card.Id));

        await SaveLabelsAsync(client, board, card.Id, design.Id, research.Id, content.Id);
        Assert.Equal(["Design", "Research", "Content"], await client.CardLabelNamesAsync(board, card.Id));
    }

    [Fact]
    public async Task A_Label_named_twice_in_a_save_is_put_on_once()
    {
        var (client, board, card) = await NewCardAsync();
        var design = await LabelAsync(client, board, "Design");

        await SaveLabelsAsync(client, board, card.Id, design.Id, design.Id);

        Assert.Equal(["Design"], await client.CardLabelNamesAsync(board, card.Id));
    }

    [Fact]
    public async Task A_save_that_names_another_Boards_Label_is_not_found_and_changes_nothing()
    {
        var (client, board, card) = await NewCardAsync();
        var (_, other) = await NewBoardAsync();
        var design = await LabelAsync(client, board, "Design");
        var foreign = await LabelAsync(client, other, "Design");
        await SaveLabelsAsync(client, board, card.Id, design.Id);
        var opened = await client.GetCardAsync(board, card.Id);

        var response = await client.PutCardAsync(board, opened with { Title = "Changed", LabelIds = [foreign.Id] });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var after = await client.GetCardAsync(board, card.Id);
        Assert.Equal(("Card", opened.Version), (after.Title, after.Version));
        Assert.Equal([design.Id], after.LabelIds);
    }

    [Fact]
    public async Task Adding_and_renaming_Labels_leaves_an_open_Card_fresh_to_save()
    {
        var (client, board, opened) = await NewCardAsync();

        var legal = await client.AddLabelAsync(board, "Legal");
        (await client.RenameLabelAsync(board, legal.Id, "Privacy")).EnsureSuccessStatusCode();
        var response = await client.PutCardAsync(board, opened with { LabelIds = [legal.Id] });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["Privacy"], await client.CardLabelNamesAsync(board, opened.Id));
    }

    [Fact]
    public async Task The_seeded_Cards_carry_their_Labels()
    {
        var client = await app.SignedInClientAsync("bob@example.test");
        var seeded = Assert.Single(await client.ListBoardsAsync(), board => board.Name == "Website relaunch");
        var view = await client.GetBoardAsync(seeded.Id);

        var labelled = view.Cards.ToDictionary(
            card => card.Title,
            card => string.Join(", ", card.LabelIds.Select(id => view.Labels.Single(label => label.Id == id).Name)));

        Assert.Equal(StartingLabels, view.Labels.Select(label => (label.Name, label.Colour)));
        Assert.Equal(
            new Dictionary<string, string>
            {
                ["Write the redirect map"] = "Content",
                ["Choose an analytics tool"] = "Research",
                ["Collect customer quotes"] = "Content, Marketing",
                ["Design the pricing page"] = "Design",
                ["Move the blog to the new CMS"] = "Development, Content",
                ["Accessibility audit"] = "Design, Research",
                ["Contact form with spam filter"] = "Development",
                ["Set up the staging environment"] = "Development",
            },
            labelled);
    }

    private async Task<(HttpClient Client, Guid Board, CardData Card)> NewCardAsync()
    {
        var client = await app.SignedInClientAsync("alice@example.test");
        var (board, lists) = await client.CreateBoardWithListsAsync("Backlog");
        return (client, board, await client.AddCardAsync(board, lists[0].Id, "Card"));
    }

    private static async Task SaveLabelsAsync(HttpClient client, Guid boardId, Guid cardId, params Guid[] labels)
    {
        var card = await client.GetCardAsync(boardId, cardId);
        (await client.PutCardAsync(boardId, card with { LabelIds = [.. labels] })).EnsureSuccessStatusCode();
    }

    private static async Task<LabelView> LabelAsync(HttpClient client, Guid boardId, string name) =>
        (await client.GetBoardAsync(boardId)).Labels.Single(label => label.Name == name);

    private static async Task<IEnumerable<(string, LabelColour)>> NamesAndColoursAsync(HttpClient client, Guid boardId) =>
        (await client.GetBoardAsync(boardId)).Labels.Select(label => (label.Name, label.Colour));

    private async Task<(HttpClient Client, Guid Board)> NewBoardAsync()
    {
        var client = await app.SignedInClientAsync("alice@example.test");
        return (client, (await client.CreateBoardAsync()).Id);
    }
}
