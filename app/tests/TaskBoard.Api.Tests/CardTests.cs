using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts;
using TaskBoard.Rules;

namespace TaskBoard.Api.Tests;

public sealed class CardTests(AppFactory app)
{
    private const string Stale = "Someone else changed this Card since you opened it.";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Website_relaunch_is_seeded_with_eight_Cards_in_their_Lists()
    {
        var client = await app.SignedInClientAsync("bob@example.test");
        var seeded = Assert.Single(await client.ListBoardsAsync(), board => board.Name == "Website relaunch");
        var view = await client.GetBoardAsync(seeded.Id);

        var titles = view.Lists.Select(list =>
            (list.Name, string.Join(" | ", view.Cards.Where(card => card.ListId == list.Id).Select(card => card.Title))));

        Assert.Equal(
            [
                ("Backlog", "Write the redirect map | Choose an analytics tool | Collect customer quotes"),
                ("In progress", "Design the pricing page | Move the blog to the new CMS"),
                ("Review", "Accessibility audit | Contact form with spam filter"),
                ("Done", "Set up the staging environment"),
            ],
            titles);
        Assert.Equal(
            "Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans.",
            Assert.Single(view.Cards, card => card.Title == "Design the pricing page").Description);
    }

    [Fact]
    public async Task A_new_Card_goes_to_the_bottom_of_its_List_with_its_title_trimmed()
    {
        var (client, board, lists) = await NewBoardAsync();
        await client.AddCardAsync(board, lists[0].Id, "First");

        var response = await client.PostCardAsync(board, lists[0].Id, "  Second ");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var added = (await response.Content.ReadFromJsonAsync<CardData>(Ct))!;
        Assert.Equal("Second", added.Title);
        Assert.Equal(["First", "Second"], await client.CardTitlesAsync(board, lists[0].Id));
        var read = await client.GetCardAsync(board, added.Id);
        Assert.Equal((lists[0].Id, "Second", "", added.Version), (read.ListId, read.Title, read.Description, read.Version));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData(201)]
    public async Task A_title_that_is_empty_or_too_long_is_refused(object? titleOrLength)
    {
        var title = titleOrLength is int length ? new string('a', length) : (string?)titleOrLength;
        var (client, board, lists) = await NewBoardAsync();
        var card = await client.AddCardAsync(board, lists[0].Id, "Kept");

        var added = await client.PostCardAsync(board, lists[0].Id, title);
        var saved = await client.PutCardAsync(board, card with { Title = title! });

        foreach (var response in new[] { added, saved })
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal(Names.Problem(title, "title"), await response.DetailAsync());
        }

        Assert.Equal(["Kept"], await client.CardTitlesAsync(board, lists[0].Id));
    }

    [Fact]
    public async Task A_description_of_more_than_10000_characters_is_refused()
    {
        var (client, board, lists) = await NewBoardAsync();
        var card = await client.AddCardAsync(board, lists[0].Id, "Card");

        var refused = await client.PutCardAsync(board, card with { Description = new string('a', 10_001) });
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Equal("", (await client.GetCardAsync(board, card.Id)).Description);

        var accepted = await client.PutCardAsync(board, card with { Description = new string('a', 10_000) });
        Assert.Equal(HttpStatusCode.NoContent, accepted.StatusCode);
        Assert.Equal(10_000, (await client.GetCardAsync(board, card.Id)).Description.Length);
    }

    [Fact]
    public async Task A_save_is_read_back_and_leaves_the_Card_where_it_is()
    {
        var (client, board, lists) = await NewBoardAsync();
        await client.AddCardAsync(board, lists[0].Id, "Above");
        var card = await client.AddCardAsync(board, lists[0].Id, "Middle");
        await client.AddCardAsync(board, lists[0].Id, "Below");

        var response = await client.PutCardAsync(board, card with { Title = " Changed ", Description = "Why\nand how" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var read = await client.GetCardAsync(board, card.Id);
        Assert.Equal(("Changed", "Why\nand how"), (read.Title, read.Description));
        Assert.True(read.Version > card.Version);
        Assert.Equal(["Above", "Changed", "Below"], await client.CardTitlesAsync(board, lists[0].Id));
    }

    [Fact]
    public async Task Saving_with_another_List_puts_the_Card_at_the_bottom_of_it()
    {
        var (client, board, lists) = await NewBoardAsync();
        var card = await client.AddCardAsync(board, lists[0].Id, "Moving");
        await client.AddCardAsync(board, lists[0].Id, "Staying");
        await client.AddCardAsync(board, lists[1].Id, "First there");
        await client.AddCardAsync(board, lists[1].Id, "Second there");

        var response = await client.PutCardAsync(board, card with { ListId = lists[1].Id });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["Staying"], await client.CardTitlesAsync(board, lists[0].Id));
        Assert.Equal(["First there", "Second there", "Moving"], await client.CardTitlesAsync(board, lists[1].Id));
    }

    [Fact]
    public async Task A_save_with_a_stale_version_is_refused_and_changes_nothing()
    {
        var (client, board, lists) = await NewBoardAsync();
        var opened = await client.AddCardAsync(board, lists[0].Id, "Card");
        await client.PutCardAsync(board, opened with { Title = "Theirs" });

        var response = await client.PutCardAsync(
            board, opened with { Title = "Mine", Description = "Mine", ListId = lists[1].Id });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(Stale, await response.DetailAsync());
        var read = await client.GetCardAsync(board, opened.Id);
        Assert.Equal(("Theirs", "", lists[0].Id), (read.Title, read.Description, read.ListId));
    }

    [Fact]
    public async Task Of_two_saves_of_one_version_at_the_same_moment_only_one_succeeds()
    {
        var (client, board, lists) = await NewBoardAsync();
        var opened = await client.AddCardAsync(board, lists[0].Id, "Card");

        var responses = await Task.WhenAll(
            client.PutCardAsync(board, opened with { Title = "One" }),
            client.PutCardAsync(board, opened with { Title = "Other" }));

        Assert.Equal(
            [HttpStatusCode.NoContent, HttpStatusCode.Conflict],
            responses.Select(response => response.StatusCode).Order());
    }

    [Fact]
    public async Task The_version_does_not_rise_when_only_other_things_change()
    {
        var (client, board, lists) = await NewBoardAsync();
        var card = await client.AddCardAsync(board, lists[0].Id, "Untouched");
        var other = await client.AddCardAsync(board, lists[0].Id, "Other");

        await client.PutCardAsync(board, other with { ListId = lists[1].Id });
        await client.AddCardAsync(board, lists[0].Id, "New");
        await client.RenameListAsync(board, lists[0].Id, "Renamed");

        Assert.Equal(card.Version, (await client.GetCardAsync(board, card.Id)).Version);
    }

    [Fact]
    public async Task Someone_who_is_not_a_Member_finds_no_Card()
    {
        var (owner, board, lists) = await NewBoardAsync();
        var card = await owner.AddCardAsync(board, lists[0].Id, "Private");
        var stranger = await app.SignedInClientAsync(await app.CreateUserAsync());

        var responses = new[]
        {
            await stranger.PostCardAsync(board, lists[0].Id, "Intruder"),
            await stranger.GetAsync($"/api/boards/{board}/cards/{card.Id}", Ct),
            await stranger.PutCardAsync(board, card with { Title = "Intruder" }),
        };

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.NotFound, response.StatusCode));
        Assert.Equal(["Private"], await owner.CardTitlesAsync(board, lists[0].Id));
    }

    [Fact]
    public async Task A_Card_and_its_List_are_reachable_only_through_their_own_Board()
    {
        var (client, board, lists) = await NewBoardAsync();
        var card = await client.AddCardAsync(board, lists[0].Id, "Here");
        var (otherBoard, otherLists) = await client.CreateBoardWithListsAsync("Elsewhere");

        var responses = new[]
        {
            await client.GetAsync($"/api/boards/{otherBoard}/cards/{card.Id}", Ct),
            await client.PutCardAsync(otherBoard, card with { ListId = otherLists[0].Id }),
            await client.PutCardAsync(board, card with { ListId = otherLists[0].Id }),
            await client.PostCardAsync(board, otherLists[0].Id, "Sneaked in"),
        };

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.NotFound, response.StatusCode));
        Assert.Equal(["Here"], await client.CardTitlesAsync(board, lists[0].Id));
        Assert.Empty(await client.CardTitlesAsync(otherBoard, otherLists[0].Id));
        Assert.Empty((await client.GetBoardAsync(otherBoard)).Cards);
    }

    private async Task<(HttpClient Client, Guid Board, ListView[] Lists)> NewBoardAsync()
    {
        var client = await app.SignedInClientAsync(await app.CreateUserAsync());
        var (board, lists) = await client.CreateBoardWithListsAsync("To do", "Doing");
        return (client, board, lists);
    }

    [Fact]
    public async Task Pasted_tabs_and_other_control_characters_are_kept()
    {
        var client = await app.SignedInClientAsync(await app.CreateUserAsync());
        var (board, lists) = await client.CreateBoardWithListsAsync("To do");
        var card = await client.AddCardAsync(board, lists[0].Id, "Name\tand\u0007bell");

        var response = await client.PutCardAsync(board, card with { Description = "Page\fbreak\u001b" });

        response.EnsureSuccessStatusCode();
        var read = await client.GetCardAsync(board, card.Id);
        Assert.Equal(("Name\tand\u0007bell", "Page\fbreak\u001b"), (read.Title, read.Description));
    }
}
