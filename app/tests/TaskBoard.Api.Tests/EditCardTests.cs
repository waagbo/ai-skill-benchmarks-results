using System.Net;
using TaskBoard.Shared.Api;
using static TaskBoard.Api.Tests.BoardSteps;

namespace TaskBoard.Api.Tests;

/// <summary>Opening a card, saving it whole, and removing it.</summary>
public class EditCardTests(TaskBoardApp app)
{
    private static readonly DateOnly Due = new(2027, 3, 5);

    [Fact]
    public async Task Opening_a_card_reads_its_fields_its_version_and_the_lists_of_the_board()
    {
        var (user, board, lists) = await BoardAsync("To do", "Done", "Gone");
        using var _ = user;
        var card = await NewCardAsync(user, board, lists[0], "A card");
        await ChangeAsync(user, HttpMethod.Delete, ApiRoutes.List(board, lists[2]));

        var opened = await OpenAsync(user, board, card);

        Assert.Equal((card, 1), (opened.Id, opened.Version));
        Assert.Equal(new CardContent(lists[0], "A card", "", null), opened.Content);
        Assert.Equal([new ListChoice(lists[0], "To do"), new ListChoice(lists[1], "Done")], opened.Lists);
    }

    [Fact]
    public async Task A_save_stores_the_whole_card_and_a_due_date_can_be_cleared()
    {
        var (user, board, lists) = await BoardAsync("To do");
        using var _ = user;
        var card = await NewCardAsync(user, board, lists[0], "A card");

        await SavedAsync(user, board, card, 1, new(lists[0], " Renamed ", "Line one\nLine two ", Due));

        var saved = await OpenAsync(user, board, card);
        Assert.Equal(new CardContent(lists[0], "Renamed", "Line one\nLine two ", Due), saved.Content);
        var tile = Assert.Single((await user.ReadAsync<BoardDetails>(ApiRoutes.Board(board))).Lists[0].Cards);
        Assert.Equal(("Renamed", Due), (tile.Title, tile.DueDate));

        await SavedAsync(user, board, card, saved.Version, new(lists[0], "Renamed", null, null));

        Assert.Equal(new CardContent(lists[0], "Renamed", "", null), (await OpenAsync(user, board, card)).Content);
    }

    [Fact]
    public async Task A_new_list_puts_the_card_at_its_bottom_and_renumbers_the_one_it_left()
    {
        var (user, board, lists) = await BoardAsync("To do", "Done");
        using var _ = user;
        var first = await NewCardAsync(user, board, lists[0], "First");
        var second = await NewCardAsync(user, board, lists[0], "Second");
        var third = await NewCardAsync(user, board, lists[0], "Third");
        await NewCardAsync(user, board, lists[1], "Old");

        await SavedAsync(user, board, first, 1, new(lists[1], "First", "", null));

        Assert.Equal(["To do: Second, Third", "Done: Old, First"], await ShownAsync(user, board));
        Assert.Equal("Second 0, Third 1", await PositionsAsync(lists[0]));
        Assert.Equal("Old 0, First 1", await PositionsAsync(lists[1]));
        Assert.Equal(2, (await OpenAsync(user, board, first)).Version);
        // Their places changed, they did not.
        Assert.Equal(1, (await OpenAsync(user, board, second)).Version);
        Assert.Equal(1, (await OpenAsync(user, board, third)).Version);
    }

    [Theory]
    [InlineData("title", 2)]
    [InlineData("description", 2)]
    [InlineData("due date", 2)]
    [InlineData("list", 2)]
    [InlineData("everything at once", 2)]
    [InlineData("nothing", 1)]
    [InlineData("space around the title", 1)]
    [InlineData("no description for an empty one", 1)]
    public async Task The_version_changes_when_and_only_when_a_field_does(string change, int version)
    {
        var (user, board, lists) = await BoardAsync("To do", "Done");
        using var _ = user;
        var card = await NewCardAsync(user, board, lists[0], "A card");
        await NewCardAsync(user, board, lists[0], "Below it");
        var as_it_is = new CardContent(lists[0], "A card", "", null);

        await SavedAsync(user, board, card, 1, change switch
        {
            "title" => as_it_is with { Title = "a card" },
            "description" => as_it_is with { Description = " " },
            "due date" => as_it_is with { DueDate = Due },
            "list" => as_it_is with { ListId = lists[1] },
            "everything at once" => new(lists[1], "Other", "Text", Due),
            "space around the title" => as_it_is with { Title = " A card " },
            "no description for an empty one" => as_it_is with { Description = null },
            _ => as_it_is,
        });

        Assert.Equal(version, (await OpenAsync(user, board, card)).Version);
        // A card that stays in its list keeps its place there.
        if (change is not ("list" or "everything at once"))
        {
            Assert.Equal(["To do: " + (change == "title" ? "a card" : "A card") + ", Below it", "Done: "], await ShownAsync(user, board));
        }
    }

    [Fact]
    public async Task What_happens_to_other_cards_and_to_lists_leaves_a_cards_version_alone()
    {
        var (user, board, lists) = await BoardAsync("To do", "Done");
        using var _ = user;
        var above = await NewCardAsync(user, board, lists[0], "Above");
        var card = await NewCardAsync(user, board, lists[0], "A card");

        await NewCardAsync(user, board, lists[0], "New");
        await SavedAsync(user, board, above, 1, new(lists[1], "Above", "", null));
        await ChangeAsync(user, HttpMethod.Put, ApiRoutes.List(board, lists[0]), new NameRequest("Renamed"));
        await user.PostAsync(ApiRoutes.ListMove(board, lists[0]), new MoveListRequest(1));

        Assert.Equal(1, (await OpenAsync(user, board, card)).Version);
        await SavedAsync(user, board, card, 1, new(lists[0], "Saved on the old version", "", null));
    }

    [Theory]
    [InlineData("changed", "This card has changed since you opened it, so nothing was saved.")]
    [InlineData("moved", "This card has changed since you opened it, so nothing was saved.")]
    [InlineData("removed", "This card has been removed, so nothing was saved.")]
    public async Task A_save_of_a_card_that_someone_else_touched_is_refused_and_stores_nothing(string how, string reason)
    {
        var (user, board, lists) = await BoardAsync("To do", "Done");
        using var _ = user;
        var card = await NewCardAsync(user, board, lists[0], "A card");
        using var other = await app.JoinAsync(board);
        var opened = await OpenAsync(user, board, card);
        switch (how)
        {
            case "changed":
                await SavedAsync(other, board, card, 1, opened.Content with { Description = "Theirs" });
                break;
            case "moved":
                await SavedAsync(other, board, card, 1, opened.Content with { ListId = lists[1] });
                break;
            default:
                await ChangeAsync(other, HttpMethod.Delete, ApiRoutes.Card(board, card));
                break;
        }

        var before = await StoredAsync(card);

        var refused = await SaveAsync(user, board, card, opened.Version, new(lists[0], "Mine", "Mine", Due));

        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal(reason, await ReasonAsync(refused));
        Assert.Equal(before, await StoredAsync(card));
    }

    [Fact]
    public async Task Of_saves_at_the_same_time_on_one_version_exactly_one_is_stored()
    {
        var (user, board, lists) = await BoardAsync("To do");
        using var _ = user;
        var card = await NewCardAsync(user, board, lists[0], "A card");
        var token = await user.TokenAsync();

        var answers = await Task.WhenAll(Enumerable.Range(1, 8).Select(i => user.SendAsync(
            HttpMethod.Put, ApiRoutes.Card(board, card),
            new SaveCardRequest(1, new(lists[0], $"Title {i}", "", null)), token)));

        var winner = Array.FindIndex(answers, answer => answer.StatusCode == HttpStatusCode.NoContent);
        Assert.Equal(7, answers.Count(answer => answer.StatusCode == HttpStatusCode.Conflict));
        var stored = await OpenAsync(user, board, card);
        Assert.Equal((2, $"Title {winner + 1}"), (stored.Version, stored.Content.Title));
    }

    [Fact]
    public async Task A_member_who_lost_access_can_neither_read_nor_save_nor_remove_the_card()
    {
        var (owner, board, lists) = await BoardAsync("To do");
        using var _ = owner;
        var card = await NewCardAsync(owner, board, lists[0], "A card");
        using var member = await app.JoinAsync(board);
        var opened = await OpenAsync(member, board, card);
        await app.SqlAsync($"""delete from "BoardMembers" where "BoardId" = '{board}' and "Role" = 'Member'""");
        var before = await StoredAsync(card);

        var read = await member.GetAsync(ApiRoutes.Card(board, card));
        var saved = await SaveAsync(member, board, card, opened.Version, opened.Content with { Title = "Mine" });
        var removed = await ChangeAsync(member, HttpMethod.Delete, ApiRoutes.Card(board, card));

        Assert.All([read, saved, removed], answer => Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode));
        Assert.Equal(before, await StoredAsync(card));
    }

    [Fact]
    public async Task A_card_of_another_board_is_not_found_under_this_one()
    {
        var (user, board, lists) = await BoardAsync("To do");
        using var _ = user;
        var other = await NewBoardAsync(user);
        var theirs = await NewListAsync(user, other, "Theirs");
        var card = await NewCardAsync(user, other, theirs, "Their card");
        var before = await StoredAsync(card);

        foreach (var id in new[] { card, Guid.NewGuid() })
        {
            var read = await user.GetAsync(ApiRoutes.Card(board, id));
            var saved = await SaveAsync(user, board, id, 1, new(lists[0], "Mine now", "", null));
            var removed = await ChangeAsync(user, HttpMethod.Delete, ApiRoutes.Card(board, id));

            Assert.All([read, saved, removed], answer => Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode));
            Assert.Equal("This card is not on the board any more.", await ReasonAsync(saved));
        }

        Assert.Equal(before, await StoredAsync(card));
    }

    [Theory]
    [InlineData("removed")]
    [InlineData("of another board")]
    [InlineData("unknown")]
    public async Task A_save_into_a_list_that_is_not_on_the_board_is_refused_and_stores_nothing(string which)
    {
        var (user, board, lists) = await BoardAsync("To do", "Gone");
        using var _ = user;
        var card = await NewCardAsync(user, board, lists[0], "A card");
        await ChangeAsync(user, HttpMethod.Delete, ApiRoutes.List(board, lists[1]));
        var other = await NewBoardAsync(user);
        var target = which switch
        {
            "removed" => lists[1],
            "of another board" => await NewListAsync(user, other, "Theirs"),
            _ => Guid.NewGuid(),
        };
        var before = await StoredAsync(card);

        var refused = await SaveAsync(user, board, card, 1, new(target, "Mine", "Mine", Due));

        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Equal("This list is not on the board any more.", await ReasonAsync(refused));
        Assert.Equal(before, await StoredAsync(card));
    }

    [Fact]
    public async Task Removing_a_card_archives_it_with_the_newest_content_and_asks_for_no_version()
    {
        var (user, board, lists) = await BoardAsync("To do");
        using var _ = user;
        var card = await NewCardAsync(user, board, lists[0], "A card");
        var below = await NewCardAsync(user, board, lists[0], "Below it");
        using var other = await app.JoinAsync(board);
        await SavedAsync(other, board, card, 1, new(lists[0], "Newest", "Theirs", Due));

        var removed = await ChangeAsync(user, HttpMethod.Delete, ApiRoutes.Card(board, card));

        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Equal(["To do: Below it"], await ShownAsync(user, board));
        Assert.Equal(HttpStatusCode.NotFound, (await user.GetAsync(ApiRoutes.Card(board, card))).StatusCode);
        Assert.Equal(1, (await OpenAsync(user, board, below)).Version);
        Assert.Equal("Newest|Theirs|2027-03-05|3|true", await app.SqlAsync(
            $"""
            select concat_ws('|', "Title", "Description", "DueDate"::text, "Version"::text, ("ArchivedAt" is not null)::text)
            from "Cards" where "Id" = '{card}'
            """));

        // Again, as after a lost answer: done, and the card stays as it was archived.
        var before = await StoredAsync(card);
        var again = await ChangeAsync(user, HttpMethod.Delete, ApiRoutes.Card(board, card));

        Assert.Equal(HttpStatusCode.NoContent, again.StatusCode);
        Assert.Equal(before, await StoredAsync(card));
    }

    public static TheoryData<string?, string?, string> Unacceptable => new()
    {
        { null, "", "Enter a title." },
        { "   ", "", "Enter a title." },
        { new string('x', 201), "", "A title can have at most 200 characters." },
        { "a\0b", "", "The title has a character that cannot be stored." },
        { "Title", new string('x', 10_001), "A description can have at most 10000 characters." },
        { "Title", "a\0b", "The description has a character that cannot be stored." },
    };

    [Theory]
    [MemberData(nameof(Unacceptable), DisableDiscoveryEnumeration = true)]
    public async Task A_save_with_text_that_cannot_be_stored_is_refused_whole(string? title, string? description, string reason)
    {
        var (user, board, lists) = await BoardAsync("To do", "Done");
        using var _ = user;
        var card = await NewCardAsync(user, board, lists[0], "A card");
        var before = await StoredAsync(card);

        var refused = await SaveAsync(user, board, card, 1, new(lists[1], title, description, Due));

        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Equal(reason, await ReasonAsync(refused));
        Assert.Equal(before, await StoredAsync(card));
    }

    [Fact]
    public async Task A_title_of_200_characters_and_a_description_of_10000_are_stored()
    {
        var (user, board, lists) = await BoardAsync("To do");
        using var _ = user;
        var card = await NewCardAsync(user, board, lists[0], "A card");
        // A character as a person counts it, not the two units C# stores it in; a line break is one.
        var (title, description) = (string.Concat(Enumerable.Repeat("🙂", 200)), new string('x', 9_999) + "\n");

        await SavedAsync(user, board, card, 1, new(lists[0], $"  {title}  ", description, null));

        var saved = (await OpenAsync(user, board, card)).Content;
        Assert.Equal((title, description), (saved.Title, saved.Description));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"version":1}""")]
    [InlineData("""{"version":1,"content":null}""")]
    [InlineData("""{"version":1,"content":{"title":"T","dueDate":"2027-13-01"}}""")]
    public async Task A_save_that_is_not_a_card_is_refused(string body)
    {
        var (user, board, lists) = await BoardAsync("To do");
        using var _ = user;
        var card = await NewCardAsync(user, board, lists[0], "A card");
        var before = await StoredAsync(card);
        using var request = new HttpRequestMessage(HttpMethod.Put, ApiRoutes.Card(board, card));
        request.Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
        request.Headers.Add(ApiRoutes.AntiforgeryHeader, await user.TokenAsync());

        var refused = await user.Http.SendAsync(request, Browser.Cancel);

        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Equal(before, await StoredAsync(card));
    }

    /// <summary>Everything the card's row holds.</summary>
    private Task<object?> StoredAsync(Guid card) =>
        app.SqlAsync($"""select row_to_json(c)::text from "Cards" c where "Id" = '{card}'""");

    private Task<object?> PositionsAsync(Guid list) => app.SqlAsync(
        $"""
        select string_agg("Title" || ' ' || "Position", ', ' order by "Position") from "Cards"
        where "ListId" = '{list}' and "ArchivedAt" is null
        """);

    private async Task<(Browser User, Guid Board, Guid[] Lists)> BoardAsync(params string[] names)
    {
        var user = await app.SignInNewUserAsync();
        var board = await NewBoardAsync(user);
        var lists = new List<Guid>();
        foreach (var name in names)
        {
            lists.Add(await NewListAsync(user, board, name));
        }

        return (user, board, [.. lists]);
    }

    private static Task<CardDetails> OpenAsync(Browser user, Guid board, Guid card) =>
        user.ReadAsync<CardDetails>(ApiRoutes.Card(board, card));

    private static Task<HttpResponseMessage> SaveAsync(
        Browser user, Guid board, Guid card, int version, CardContent content) =>
        ChangeAsync(user, HttpMethod.Put, ApiRoutes.Card(board, card), new SaveCardRequest(version, content));

    private static async Task SavedAsync(Browser user, Guid board, Guid card, int version, CardContent content) =>
        Assert.Equal(HttpStatusCode.NoContent, (await SaveAsync(user, board, card, version, content)).StatusCode);
}
