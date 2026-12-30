using System.Net;
using TaskBoard.Shared.Api;
using static TaskBoard.Api.Tests.BoardSteps;

namespace TaskBoard.Api.Tests;

/// <summary>Moving a card to a place in its own list or in another one, as a drag does.</summary>
public class MoveCardTests(TaskBoardApp app)
{
    [Theory]
    [InlineData("C", null, "To do: C, A, B, D")] // To the top.
    [InlineData("A", "C", "To do: B, C, A, D")] // Down.
    [InlineData("D", "A", "To do: A, D, B, C")] // Up.
    [InlineData("A", "D", "To do: B, C, D, A")] // Below the last card.
    public async Task A_card_moves_within_its_list_and_the_order_stays(string title, string? after, string shown)
    {
        var (user, board, lists) = await BoardAsync("To do");
        using var _ = user;
        var cards = await CardsAsync(user, board, lists[0], "A", "B", "C", "D");

        var moved = await MoveAsync(user, board, cards[title], 1, lists[0], after is null ? null : cards[after]);

        Assert.Equal(HttpStatusCode.NoContent, moved.StatusCode);
        Assert.Equal([shown], await ShownAsync(user, board));
        await PositionsAreCountedFromZeroAsync(lists[0]);
        // The card that was moved has a new version. Those that only made way have the old one.
        var versions = await VersionsAsync(user, board);
        Assert.Equal(cards.Keys.Order().Select(card => card == title ? 2 : 1), cards.Keys.Order().Select(card => versions[card]));
    }

    [Theory]
    [InlineData(null, "Done: A, X, Y")]
    [InlineData("X", "Done: X, A, Y")]
    [InlineData("Y", "Done: X, Y, A")]
    public async Task A_card_moves_to_a_place_in_another_list(string? after, string shown)
    {
        var (user, board, lists) = await BoardAsync("To do", "Done");
        using var _ = user;
        var cards = await CardsAsync(user, board, lists[0], "A", "B");
        var there = await CardsAsync(user, board, lists[1], "X", "Y");

        var moved = await MoveAsync(user, board, cards["A"], 1, lists[1], after is null ? null : there[after]);

        Assert.Equal(HttpStatusCode.NoContent, moved.StatusCode);
        Assert.Equal(["To do: B", shown], await ShownAsync(user, board));
        await PositionsAreCountedFromZeroAsync(lists[0]);
        await PositionsAreCountedFromZeroAsync(lists[1]);
        var versions = await VersionsAsync(user, board);
        Assert.Equal((2, 1, 1, 1), (versions["A"], versions["B"], versions["X"], versions["Y"]));
    }

    [Fact]
    public async Task A_card_moves_into_an_empty_list()
    {
        var (user, board, lists) = await BoardAsync("To do", "Done");
        using var _ = user;
        var cards = await CardsAsync(user, board, lists[0], "A", "B");

        var moved = await MoveAsync(user, board, cards["B"], 1, lists[1], null);

        Assert.Equal(HttpStatusCode.NoContent, moved.StatusCode);
        Assert.Equal(["To do: A", "Done: B"], await ShownAsync(user, board));
    }

    [Theory]
    [InlineData("A", null)]
    [InlineData("B", "A")]
    [InlineData("C", "B")]
    public async Task A_card_dropped_where_it_is_keeps_its_version(string title, string? after)
    {
        var (user, board, lists) = await BoardAsync("To do");
        using var _ = user;
        var cards = await CardsAsync(user, board, lists[0], "A", "B", "C");
        var before = await StoredAsync(board);

        var moved = await MoveAsync(user, board, cards[title], 1, lists[0], after is null ? null : cards[after]);

        Assert.Equal(HttpStatusCode.NoContent, moved.StatusCode);
        Assert.Equal(before, await StoredAsync(board));
    }

    [Theory]
    [InlineData("changed", "This card has changed since the board was loaded, so it was not moved.")]
    [InlineData("moved", "This card has changed since the board was loaded, so it was not moved.")]
    [InlineData("removed", "This card has been removed, so it was not moved.")]
    public async Task A_move_of_a_card_that_someone_else_touched_is_refused(string how, string reason)
    {
        var (user, board, lists) = await BoardAsync("To do", "Done");
        using var _ = user;
        var cards = await CardsAsync(user, board, lists[0], "A", "B");
        using var other = await app.JoinAsync(board);
        var answer = how switch
        {
            "changed" => await ChangeAsync(
                other, HttpMethod.Put, ApiRoutes.Card(board, cards["B"]),
                new SaveCardRequest(1, new(lists[0], "B", "Theirs", null))),
            "moved" => await MoveAsync(other, board, cards["B"], 1, lists[0], null),
            _ => await ChangeAsync(other, HttpMethod.Delete, ApiRoutes.Card(board, cards["B"])),
        };
        Assert.Equal(HttpStatusCode.NoContent, answer.StatusCode);
        var before = await StoredAsync(board);

        var refused = await MoveAsync(user, board, cards["B"], 1, lists[1], null);

        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal(reason, await ReasonAsync(refused));
        Assert.Equal(before, await StoredAsync(board));
    }

    [Theory]
    [InlineData("removed")]
    [InlineData("of another board")]
    [InlineData("unknown")]
    public async Task A_move_into_a_list_that_is_not_on_the_board_is_refused(string which)
    {
        var (user, board, lists) = await BoardAsync("To do", "Gone");
        using var _ = user;
        var cards = await CardsAsync(user, board, lists[0], "A", "B");
        await ChangeAsync(user, HttpMethod.Delete, ApiRoutes.List(board, lists[1]));
        var other = await NewBoardAsync(user);
        var target = which switch
        {
            "removed" => lists[1],
            "of another board" => await NewListAsync(user, other, "Theirs"),
            _ => Guid.NewGuid(),
        };
        var before = await StoredAsync(board);

        var refused = await MoveAsync(user, board, cards["A"], 1, target, null);

        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Equal("This list is not on the board any more.", await ReasonAsync(refused));
        Assert.Equal(before, await StoredAsync(board));
    }

    [Theory]
    [InlineData("in another list")]
    [InlineData("removed")]
    [InlineData("of another board")]
    [InlineData("unknown")]
    [InlineData("the card itself")]
    public async Task A_move_after_a_card_that_is_not_in_that_list_is_refused(string which)
    {
        var (user, board, lists) = await BoardAsync("To do", "Done", "Other");
        using var _ = user;
        var cards = await CardsAsync(user, board, lists[0], "A", "B");
        var there = await CardsAsync(user, board, lists[1], "X", "Gone");
        var elsewhere = await CardsAsync(user, board, lists[2], "Elsewhere");
        await ChangeAsync(user, HttpMethod.Delete, ApiRoutes.Card(board, there["Gone"]));
        var other = await NewBoardAsync(user);
        var theirs = await NewCardAsync(user, other, await NewListAsync(user, other, "Theirs"), "Theirs");
        var after = which switch
        {
            "in another list" => elsewhere["Elsewhere"],
            "removed" => there["Gone"],
            "of another board" => theirs,
            "the card itself" => cards["A"],
            _ => Guid.NewGuid(),
        };
        var before = await StoredAsync(board);

        var refused = await MoveAsync(user, board, cards["A"], 1, lists[1], after);

        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal(
            "The card above that place is not in that list any more, so the card was not moved.",
            await ReasonAsync(refused));
        Assert.Equal(before, await StoredAsync(board));
    }

    [Fact]
    public async Task A_card_of_another_board_cannot_be_moved_from_this_one()
    {
        var (user, board, lists) = await BoardAsync("To do");
        using var _ = user;
        var other = await NewBoardAsync(user);
        var theirs = await NewCardAsync(user, other, await NewListAsync(user, other, "Theirs"), "Their card");
        var before = await StoredAsync(other);

        foreach (var id in new[] { theirs, Guid.NewGuid() })
        {
            var refused = await MoveAsync(user, board, id, 1, lists[0], null);

            Assert.Equal(HttpStatusCode.NotFound, refused.StatusCode);
            Assert.Equal("This card is not on the board any more.", await ReasonAsync(refused));
        }

        Assert.Equal(before, await StoredAsync(other));
    }

    [Fact]
    public async Task Who_is_not_a_member_of_the_board_cannot_move_its_cards()
    {
        var (owner, board, lists) = await BoardAsync("To do");
        using var _ = owner;
        var cards = await CardsAsync(owner, board, lists[0], "A", "B");
        using var stranger = await app.SignInNewUserAsync();
        var before = await StoredAsync(board);

        var refused = await MoveAsync(stranger, board, cards["B"], 1, lists[0], null);

        Assert.Equal(HttpStatusCode.NotFound, refused.StatusCode);
        Assert.Equal(before, await StoredAsync(board));
    }

    [Fact]
    public async Task Moves_at_the_same_time_never_leave_two_cards_in_one_position()
    {
        var (user, board, lists) = await BoardAsync("To do", "Done");
        using var _ = user;
        var here = await CardsAsync(user, board, lists[0], "A", "B", "C", "D", "E", "F");
        var there = await CardsAsync(user, board, lists[1], "U", "V", "W", "X", "Y", "Z");
        var token = await user.TokenAsync();
        Task<HttpResponseMessage> Move(Guid card, Guid list, Guid? after) => user.SendAsync(
            HttpMethod.Post, ApiRoutes.CardMove(board, card), new MoveCardRequest(1, list, after), token);

        // Both ways at once, within each list and into the other, each card once.
        var answers = await Task.WhenAll(
            Move(here["A"], lists[1], null), Move(here["B"], lists[1], there["Z"]),
            Move(there["U"], lists[0], null), Move(there["V"], lists[0], here["F"]),
            Move(here["C"], lists[0], here["E"]), Move(here["D"], lists[0], null),
            Move(there["W"], lists[1], there["Y"]), Move(there["X"], lists[1], null));

        Assert.All(answers, answer => Assert.Equal(HttpStatusCode.NoContent, answer.StatusCode));
        await PositionsAreCountedFromZeroAsync(lists[0]);
        await PositionsAreCountedFromZeroAsync(lists[1]);
        var shown = await user.ReadAsync<BoardDetails>(ApiRoutes.Board(board));
        Assert.Equal(
            [.. here.Keys.Concat(there.Keys).Order()],
            shown.Lists.SelectMany(list => list.Cards).Select(card => card.Title).Order());
    }

    /// <summary>The cards of the list that are not removed are at 0, 1, 2 and so on: no two in one place.</summary>
    private async Task PositionsAreCountedFromZeroAsync(Guid list) => Assert.Equal(
        true,
        await app.SqlAsync(
            $"""
            select coalesce(array_agg("Position" order by "Position") = array(select generate_series(0, count(*)::int - 1)
                from "Cards" where "ListId" = '{list}' and "ArchivedAt" is null), true)
            from "Cards" where "ListId" = '{list}' and "ArchivedAt" is null
            """));

    /// <summary>Everything that the rows of the board's cards hold.</summary>
    private Task<object?> StoredAsync(Guid board) => app.SqlAsync(
        $"""
        select json_agg(c order by c."Id")::text from "Cards" c
        join "Lists" l on l."Id" = c."ListId" where l."BoardId" = '{board}'
        """);

    private static async Task<Dictionary<string, int>> VersionsAsync(Browser user, Guid board) =>
        (await user.ReadAsync<BoardDetails>(ApiRoutes.Board(board))).Lists
            .SelectMany(list => list.Cards)
            .ToDictionary(card => card.Title, card => card.Version);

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

    private static async Task<Dictionary<string, Guid>> CardsAsync(Browser user, Guid board, Guid list, params string[] titles)
    {
        var cards = new Dictionary<string, Guid>();
        foreach (var title in titles)
        {
            cards.Add(title, await NewCardAsync(user, board, list, title));
        }

        return cards;
    }

    private static Task<HttpResponseMessage> MoveAsync(
        Browser user, Guid board, Guid card, int version, Guid list, Guid? after) =>
        ChangeAsync(user, HttpMethod.Post, ApiRoutes.CardMove(board, card), new MoveCardRequest(version, list, after));
}
