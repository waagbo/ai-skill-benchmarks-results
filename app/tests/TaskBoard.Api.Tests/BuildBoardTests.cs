using System.Net;
using TaskBoard.Shared.Api;
using static TaskBoard.Api.Tests.BoardSteps;

namespace TaskBoard.Api.Tests;

/// <summary>Creating boards, lists and cards, and ordering and removing lists.</summary>
public class BuildBoardTests(TaskBoardApp app)
{
    [Fact]
    public async Task A_new_board_has_its_creator_as_Owner_the_five_labels_and_no_lists()
    {
        using var user = await SignInNewUserAsync();

        var id = await CreatedAsync(user, ApiRoutes.Boards, new NewBoardRequest(Guid.NewGuid(), "  Office move "));

        var listed = Assert.Single(await user.ReadAsync<BoardSummary[]>(ApiRoutes.Boards));
        Assert.Equal((id, "Office move"), (listed.Id, listed.Name));
        var board = await user.ReadAsync<BoardDetails>(ApiRoutes.Board(id));
        Assert.Empty(board.Lists);
        Assert.Single(board.Members);
        Assert.Equal("Owner", await app.SqlAsync($"""select "Role" from "BoardMembers" where "BoardId" = '{id}'"""));
        Assert.Equal(
            "Content:Purple, Design:Orange, Development:Blue, Marketing:Pink, Research:Teal",
            await app.SqlAsync(
                $"""select string_agg("Name" || ':' || "Color", ', ' order by "Name") from "Labels" where "BoardId" = '{id}'"""));
    }

    [Fact]
    public async Task A_new_list_goes_last_and_a_new_card_to_the_bottom_of_its_list()
    {
        using var user = await SignInNewUserAsync();
        var board = await NewBoardAsync(user);

        var toDo = await NewListAsync(user, board, "To do");
        await NewListAsync(user, board, "Done");
        await NewCardAsync(user, board, toDo, "First");
        await NewCardAsync(user, board, toDo, " Second ");

        Assert.Equal(["To do: First, Second", "Done: "], await ShownAsync(user, board));
    }

    [Fact]
    public async Task Adds_at_the_same_time_all_succeed_in_different_positions()
    {
        using var user = await SignInNewUserAsync();
        var board = await NewBoardAsync(user);
        var list = await NewListAsync(user, board, "To do");
        var token = await user.TokenAsync();

        var lists = await Task.WhenAll(Enumerable.Range(1, 8).Select(i =>
            user.SendAsync(HttpMethod.Post, ApiRoutes.Lists(board), new NewListRequest(Guid.NewGuid(), $"List {i}"), token)));
        var cards = await Task.WhenAll(Enumerable.Range(1, 8).Select(i =>
            user.SendAsync(HttpMethod.Post, ApiRoutes.Cards(board, list), new NewCardRequest(Guid.NewGuid(), $"Card {i}"), token)));

        Assert.All(lists.Concat(cards), response => Assert.Equal(HttpStatusCode.Created, response.StatusCode));
        Assert.Equal("0,1,2,3,4,5,6,7,8", await ListPositionsAsync(board));
        Assert.Equal(
            "0,1,2,3,4,5,6,7",
            await app.SqlAsync(
                $"""select string_agg("Position"::text, ',' order by "Position") from "Cards" where "ListId" = '{list}'"""));
    }

    [Fact]
    public async Task A_list_can_be_renamed()
    {
        using var user = await SignInNewUserAsync();
        var board = await NewBoardAsync(user);
        var list = await NewListAsync(user, board, "To do");

        var response = await ChangeAsync(user, HttpMethod.Put, ApiRoutes.List(board, list), new NameRequest(" Doing "));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["Doing: "], await ShownAsync(user, board));
    }

    [Fact]
    public async Task A_list_moves_one_step_left_or_right_and_stays_at_the_ends()
    {
        using var user = await SignInNewUserAsync();
        var board = await NewBoardAsync(user);
        var a = await NewListAsync(user, board, "A");
        var b = await NewListAsync(user, board, "B");
        var c = await NewListAsync(user, board, "C");

        async Task<string> MoveAsync(Guid list, int offset)
        {
            var response = await user.PostAsync(ApiRoutes.ListMove(board, list), new MoveListRequest(offset));
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            var shown = await user.ReadAsync<BoardDetails>(ApiRoutes.Board(board));
            return string.Concat(shown.Lists.Select(l => l.Name));
        }

        Assert.Equal("ACB", await MoveAsync(c, -1));
        Assert.Equal("CAB", await MoveAsync(a, 1));
        Assert.Equal("CAB", await MoveAsync(c, -1));
        Assert.Equal("CAB", await MoveAsync(b, 1));
    }

    [Fact]
    public async Task Moves_at_the_same_time_leave_every_list_in_a_position_of_its_own()
    {
        using var user = await SignInNewUserAsync();
        var board = await NewBoardAsync(user);
        var lists = new List<Guid>();
        foreach (var name in new[] { "A", "B", "C", "D", "E" })
        {
            lists.Add(await NewListAsync(user, board, name));
        }

        var token = await user.TokenAsync();
        var moves = await Task.WhenAll(Enumerable.Range(0, 20).Select(i => user.SendAsync(
            HttpMethod.Post, ApiRoutes.ListMove(board, lists[i % 5]), new MoveListRequest(i % 2 == 0 ? -1 : 1), token)));

        Assert.All(moves, response => Assert.Equal(HttpStatusCode.NoContent, response.StatusCode));
        Assert.Equal("0,1,2,3,4", await ListPositionsAsync(board));
    }

    [Fact]
    public async Task A_list_is_removed_only_when_it_has_no_cards_and_the_answer_says_why()
    {
        using var user = await SignInNewUserAsync();
        var board = await NewBoardAsync(user);
        var list = await NewListAsync(user, board, "To do");
        var card = await NewCardAsync(user, board, list, "A card");
        await NewListAsync(user, board, "Done");

        var refused = await ChangeAsync(user, HttpMethod.Delete, ApiRoutes.List(board, list));

        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("This list still has cards. Move or remove them first.", await ReasonAsync(refused));
        Assert.Equal(["To do: A card", "Done: "], await ShownAsync(user, board));

        // Removing a card comes later: an archived card does not count.
        await app.SqlAsync($"""update "Cards" set "ArchivedAt" = now() where "Id" = '{card}'""");
        var removed = await ChangeAsync(user, HttpMethod.Delete, ApiRoutes.List(board, list));

        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Equal(["Done: "], await ShownAsync(user, board));
        Assert.Equal(true, await app.SqlAsync($"""select "ArchivedAt" is not null from "Lists" where "Id" = '{list}'"""));
    }

    [Fact]
    public async Task A_card_added_while_its_list_is_removed_is_never_taken_along()
    {
        using var user = await SignInNewUserAsync();
        var board = await NewBoardAsync(user);
        var lists = new List<Guid>();
        for (var i = 0; i < 10; i++)
        {
            lists.Add(await NewListAsync(user, board, $"List {i}"));
        }

        var token = await user.TokenAsync();
        var pairs = await Task.WhenAll(lists.Select(async list =>
        {
            var add = user.SendAsync(HttpMethod.Post, ApiRoutes.Cards(board, list), new NewCardRequest(Guid.NewGuid(), "Just in"), token);
            var remove = user.SendAsync(HttpMethod.Delete, ApiRoutes.List(board, list), token: token);
            return ((await add).StatusCode, (await remove).StatusCode);
        }));

        // Whichever came first, the other one is refused.
        Assert.All(pairs, pair => Assert.Contains(
            pair,
            new[] { (HttpStatusCode.Created, HttpStatusCode.Conflict), (HttpStatusCode.NotFound, HttpStatusCode.NoContent) }));
        Assert.Equal(0L, await app.SqlAsync(
            $"""
            select count(*) from "Cards" c join "Lists" l on l."Id" = c."ListId"
            where l."BoardId" = '{board}' and l."ArchivedAt" is not null
            """));
    }

    [Fact]
    public async Task A_change_to_a_list_that_was_removed_says_so()
    {
        using var user = await SignInNewUserAsync();
        var board = await NewBoardAsync(user);
        var list = await NewListAsync(user, board, "To do");
        await ChangeAsync(user, HttpMethod.Delete, ApiRoutes.List(board, list));

        foreach (var (method, route, body) in ChangesToAList(board, list))
        {
            var response = await ChangeAsync(user, method, route, body);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal("This list is not on the board any more.", await ReasonAsync(response));
        }
    }

    [Fact]
    public async Task A_list_of_another_board_is_refused()
    {
        using var user = await SignInNewUserAsync();
        var board = await NewBoardAsync(user);
        var other = await NewBoardAsync(user);
        var list = await NewListAsync(user, other, "Theirs");
        await NewListAsync(user, other, "Next");

        foreach (var (method, route, body) in ChangesToAList(board, list))
        {
            Assert.Equal(HttpStatusCode.NotFound, (await ChangeAsync(user, method, route, body)).StatusCode);
        }

        Assert.Equal(["Theirs: ", "Next: "], await ShownAsync(user, other));
        Assert.Empty(await ShownAsync(user, board));
    }

    [Fact]
    public async Task Only_a_member_can_change_a_board_and_need_not_be_its_Owner()
    {
        using var owner = await SignInNewUserAsync();
        var board = await NewBoardAsync(owner);
        var list = await NewListAsync(owner, board, "To do");
        using var other = app.NewBrowser();
        var email = await app.NewUserAsync();
        await other.SignInAsync(email);
        var changes = ChangesToAList(board, list)
            .Append((HttpMethod.Post, ApiRoutes.Lists(board), new NewListRequest(Guid.NewGuid(), "Theirs")))
            .ToList();

        foreach (var (method, route, body) in changes)
        {
            Assert.Equal(HttpStatusCode.NotFound, (await ChangeAsync(other, method, route, body)).StatusCode);
        }

        Assert.Equal(["To do: "], await ShownAsync(owner, board));

        await app.SqlAsync(
            $"""
            insert into "BoardMembers" ("BoardId", "UserId", "Role")
            select '{board}', "Id", 'Member' from "AspNetUsers" where "Email" = '{email}'
            """);
        var answers = new List<HttpStatusCode>();
        foreach (var (method, route, body) in changes)
        {
            answers.Add((await ChangeAsync(other, method, route, body)).StatusCode);
        }

        // Rename, move, add a card, remove (the list has that card now, so it stays), add a list.
        Assert.Equal(
            [
                HttpStatusCode.NoContent, HttpStatusCode.NoContent, HttpStatusCode.Created,
                HttpStatusCode.Conflict, HttpStatusCode.Created,
            ],
            answers);
    }

    [Theory]
    [InlineData("board", "Enter a name.", "A name can have at most 200 characters.")]
    [InlineData("list", "Enter a name.", "A name can have at most 200 characters.")]
    [InlineData("renamed list", "Enter a name.", "A name can have at most 200 characters.")]
    [InlineData("card", "Enter a title.", "A title can have at most 200 characters.")]
    public async Task A_blank_or_too_long_name_or_title_is_refused(string of, string blank, string tooLong)
    {
        using var user = await SignInNewUserAsync();
        var board = await NewBoardAsync(user);
        var list = await NewListAsync(user, board, "To do");
        Task<HttpResponseMessage> SendAsync(string? text) => of switch
        {
            "board" => user.PostAsync(ApiRoutes.Boards, new NewBoardRequest(Guid.NewGuid(), text)),
            "list" => user.PostAsync(ApiRoutes.Lists(board), new NewListRequest(Guid.NewGuid(), text)),
            "renamed list" => ChangeAsync(user, HttpMethod.Put, ApiRoutes.List(board, list), new NameRequest(text)),
            _ => user.PostAsync(ApiRoutes.Cards(board, list), new NewCardRequest(Guid.NewGuid(), text)),
        };
        async Task<object?> StoredAsync() => await app.SqlAsync(
            """select (select string_agg("Name", ',' order by "Id") from "Boards") || (select string_agg("Name", ',' order by "Id") from "Lists") || (select count(*) from "Cards")""");
        var before = await StoredAsync();

        foreach (var (text, reason) in new[] { (null, blank), ("   ", blank), (new string('x', 201), tooLong) })
        {
            var refused = await SendAsync(text);

            Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
            Assert.Equal(reason, await ReasonAsync(refused));
        }

        Assert.Equal(before, await StoredAsync());
        Assert.True((await SendAsync(new string('x', 200))).IsSuccessStatusCode);
    }

    [Fact]
    public async Task A_list_added_or_moved_on_a_board_with_a_removed_list_takes_the_right_place()
    {
        using var user = await SignInNewUserAsync();
        var board = await NewBoardAsync(user);
        var a = await NewListAsync(user, board, "A");
        var b = await NewListAsync(user, board, "B");
        var c = await NewListAsync(user, board, "C");
        await ChangeAsync(user, HttpMethod.Delete, ApiRoutes.List(board, b));
        async Task MoveAsync(Guid list, int offset) =>
            Assert.Equal(
                HttpStatusCode.NoContent,
                (await user.PostAsync(ApiRoutes.ListMove(board, list), new MoveListRequest(offset))).StatusCode);

        await NewListAsync(user, board, "D");
        Assert.Equal(["A: ", "C: ", "D: "], await ShownAsync(user, board));

        await MoveAsync(c, -1); // One step, over the list that shows there, not over the removed one.
        Assert.Equal(["C: ", "A: ", "D: "], await ShownAsync(user, board));
        await MoveAsync(a, 1);
        Assert.Equal(["C: ", "D: ", "A: "], await ShownAsync(user, board));
        Assert.Equal("0,1,2", await ListPositionsAsync(board));
    }

    [Fact]
    public async Task The_same_request_again_is_done_and_makes_nothing_twice()
    {
        using var user = await SignInNewUserAsync();
        var (board, list, card) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        foreach (var (route, id, body) in NewItems(board, list, card))
        {
            Assert.Equal(id, await CreatedAsync(user, route, body));
            Assert.Equal(id, await CreatedAsync(user, route, body));
        }

        Assert.Single(await user.ReadAsync<BoardSummary[]>(ApiRoutes.Boards));
        Assert.Equal(["To do: A card"], await ShownAsync(user, board));
    }

    [Fact]
    public async Task The_same_request_twice_at_the_same_time_makes_one_item()
    {
        using var user = await SignInNewUserAsync();
        var (board, list, card) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var token = await user.TokenAsync();

        foreach (var (route, _, body) in NewItems(board, list, card))
        {
            var answers = await Task.WhenAll(Enumerable.Range(0, 6)
                .Select(_ => user.SendAsync(HttpMethod.Post, route, body, token)));

            Assert.All(answers, answer => Assert.Equal(HttpStatusCode.Created, answer.StatusCode));
        }

        Assert.Single(await user.ReadAsync<BoardSummary[]>(ApiRoutes.Boards));
        Assert.Equal(["To do: A card"], await ShownAsync(user, board));
    }

    [Fact]
    public async Task An_id_that_is_taken_elsewhere_is_refused_without_a_word_about_what_has_it()
    {
        using var owner = await SignInNewUserAsync();
        var (board, list, card) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        foreach (var (route, _, body) in NewItems(board, list, card))
        {
            await CreatedAsync(owner, route, body);
        }

        using var other = await SignInNewUserAsync();
        var theirBoard = await NewBoardAsync(other);
        var theirList = await NewListAsync(other, theirBoard, "Theirs");
        // The owner's own second board is elsewhere too.
        var second = await NewBoardAsync(owner);
        var secondList = await NewListAsync(owner, second, "Second");

        foreach (var (user, route, body) in new (Browser, string, object)[]
        {
            (other, ApiRoutes.Boards, new NewBoardRequest(board, "Mine now")),
            (other, ApiRoutes.Lists(theirBoard), new NewListRequest(list, "Mine now")),
            (other, ApiRoutes.Cards(theirBoard, theirList), new NewCardRequest(card, "Mine now")),
            (owner, ApiRoutes.Lists(second), new NewListRequest(list, "To do")),
            (owner, ApiRoutes.Cards(second, secondList), new NewCardRequest(card, "A card")),
        })
        {
            var refused = await user.PostAsync(route, body);

            Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
            Assert.Equal("This could not be added. Reload the page and try again.", await ReasonAsync(refused));
        }

        Assert.Equal(theirBoard, Assert.Single(await other.ReadAsync<BoardSummary[]>(ApiRoutes.Boards)).Id);
        Assert.Equal(["Theirs: "], await ShownAsync(other, theirBoard));
        Assert.Equal(["To do: A card"], await ShownAsync(owner, board));
        Assert.Equal(["Second: "], await ShownAsync(owner, second));
    }

    [Fact]
    public async Task A_new_item_without_an_id_is_refused()
    {
        using var user = await SignInNewUserAsync();
        var board = await NewBoardAsync(user);
        var list = await NewListAsync(user, board, "To do");

        foreach (var (route, _, body) in NewItems(Guid.Empty, Guid.Empty, Guid.Empty))
        {
            var actual = route
                .Replace(ApiRoutes.Cards(Guid.Empty, Guid.Empty), ApiRoutes.Cards(board, list))
                .Replace(ApiRoutes.Lists(Guid.Empty), ApiRoutes.Lists(board));

            Assert.Equal(HttpStatusCode.BadRequest, (await user.PostAsync(actual, body)).StatusCode);
        }

        Assert.Equal(["To do: "], await ShownAsync(user, board));
    }

    /// <summary>A new board, a list on it and a card in that, under these ids.</summary>
    private static (string Route, Guid Id, object Body)[] NewItems(Guid board, Guid list, Guid card) =>
    [
        (ApiRoutes.Boards, board, new NewBoardRequest(board, "A board")),
        (ApiRoutes.Lists(board), list, new NewListRequest(list, "To do")),
        (ApiRoutes.Cards(board, list), card, new NewCardRequest(card, "A card")),
    ];

    /// <summary>Every request that changes one list.</summary>
    private static (HttpMethod, string, object?)[] ChangesToAList(Guid board, Guid list) =>
    [
        (HttpMethod.Put, ApiRoutes.List(board, list), new NameRequest("Renamed")),
        (HttpMethod.Post, ApiRoutes.ListMove(board, list), new MoveListRequest(1)),
        (HttpMethod.Post, ApiRoutes.Cards(board, list), new NewCardRequest(Guid.NewGuid(), "A card")),
        (HttpMethod.Delete, ApiRoutes.List(board, list), null),
    ];

    private Task<object?> ListPositionsAsync(Guid board) => app.SqlAsync(
        $"""
        select string_agg("Position"::text, ',' order by "Position") from "Lists"
        where "BoardId" = '{board}' and "ArchivedAt" is null
        """);

    private Task<Browser> SignInNewUserAsync() => app.SignInNewUserAsync();
}
