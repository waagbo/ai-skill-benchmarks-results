using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskBoard.Api.Tests.Support;
using TaskBoard.Contracts.Boards;
using TaskBoard.Contracts.Lists;

namespace TaskBoard.Api.Tests.Lists;

public sealed class ListTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task Added_lists_appear_at_the_right_end_of_the_board()
    {
        var (alice, board) = await NewBoardAsync();

        Assert.Equal(HttpStatusCode.Created, (await AddAsync(alice, board, "  To do ")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await AddAsync(alice, board, "Doing")).StatusCode);

        Assert.Equal(["To do", "Doing"], await NamesAsync(alice, board));
    }

    [Fact]
    public async Task A_list_can_be_renamed_and_keeps_its_place()
    {
        var (alice, board) = await NewBoardAsync("To do", "Doing", "Done");

        var response = await RenameAsync(alice, board, board.Lists[1].Id, " In progress ");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["To do", "In progress", "Done"], await NamesAsync(alice, board));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx")]
    public async Task A_list_needs_a_name_within_the_limit(string? name)
    {
        var (alice, board) = await NewBoardAsync("To do");

        Assert.Equal(HttpStatusCode.BadRequest, (await AddAsync(alice, board, name)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await RenameAsync(alice, board, board.Lists[0].Id, name)).StatusCode);
        Assert.Equal(["To do"], await NamesAsync(alice, board));
    }

    [Fact]
    public async Task List_names_are_unique_within_a_board_whatever_their_case()
    {
        var (alice, board) = await NewBoardAsync("To do", "Done");
        var (_, other) = await NewBoardAsync();

        Assert.Equal(HttpStatusCode.Conflict, (await AddAsync(alice, board, " to DO ")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await RenameAsync(alice, board, board.Lists[1].Id, "TO DO")).StatusCode);
        Assert.Equal(["To do", "Done"], await NamesAsync(alice, board));

        // A List may change the case of its own name, and another Board may use the same names.
        Assert.Equal(HttpStatusCode.NoContent, (await RenameAsync(alice, board, board.Lists[0].Id, "To Do")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await AddAsync(alice, other, "To do")).StatusCode);
    }

    [Theory]
    [InlineData(1, ListDirection.Left, new[] { "B", "A", "C" })]
    [InlineData(1, ListDirection.Right, new[] { "A", "C", "B" })]
    [InlineData(0, ListDirection.Left, new[] { "A", "B", "C" })]
    [InlineData(2, ListDirection.Right, new[] { "A", "B", "C" })]
    public async Task A_list_moves_one_place_and_stays_put_at_the_edge(int index, ListDirection direction, string[] expected)
    {
        var (alice, board) = await NewBoardAsync("A", "B", "C");

        var response = await MoveAsync(alice, board, board.Lists[index].Id, direction);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(expected, await NamesAsync(alice, board));
    }

    [Fact]
    public async Task A_list_moves_with_its_cards_and_the_order_survives_a_restart()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var board = await alice.SeededBoardAsync();

        (await MoveAsync(alice, board, board.Lists[3].Id, ListDirection.Left)).EnsureSuccessStatusCode();
        (await MoveAsync(alice, board, board.Lists[3].Id, ListDirection.Left)).EnsureSuccessStatusCode();
        await app.RestartAsync();
        alice = await app.SignInAsync(Seed.Alice);
        var after = await alice.SeededBoardAsync();

        Assert.Equal(["Backlog", "Done", "In progress", "Review"], after.Lists.Select(l => l.Name));
        Assert.Equal(["Set up the staging environment"], after.Lists[1].Cards.Select(c => c.Title));
    }

    [Fact]
    public async Task Lists_moved_at_the_same_moment_move_one_after_the_other()
    {
        for (var attempt = 0; attempt < 30; attempt++)
        {
            var (alice, board) = await NewBoardAsync("A", "B", "C");

            await Task.WhenAll(
                MoveAsync(alice, board, board.Lists[1].Id, ListDirection.Left),
                MoveAsync(alice, board, board.Lists[2].Id, ListDirection.Left));

            // B first gives B A C and then B C A; C first gives A C B and then A B C again.
            var order = string.Concat(await NamesAsync(alice, board));
            Assert.Contains(order, new[] { "BCA", "ABC" });
        }
    }

    [Fact]
    public async Task A_direction_must_be_left_or_right()
    {
        var (alice, board) = await NewBoardAsync("A", "B");

        var response = await alice.PostAsync(
            $"/api/boards/{board.Id}/lists/{board.Lists[0].Id}/move", new { direction = 7 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["A", "B"], await NamesAsync(alice, board));
    }

    [Fact]
    public async Task A_list_without_cards_can_be_removed_and_its_name_used_again()
    {
        var (alice, board) = await NewBoardAsync("A", "B", "C");
        var removed = board.Lists[1].Id;

        var response = await RemoveAsync(alice, board, removed);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["A", "C"], await NamesAsync(alice, board));
        Assert.Equal(HttpStatusCode.NotFound, (await RemoveAsync(alice, board, removed)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await RenameAsync(alice, board, removed, "Back")).StatusCode);

        // The other Lists still move past the gap, and the name is free.
        (await MoveAsync(alice, board, board.Lists[2].Id, ListDirection.Left)).EnsureSuccessStatusCode();
        (await AddAsync(alice, board, "B")).EnsureSuccessStatusCode();
        Assert.Equal(["C", "A", "B"], await NamesAsync(alice, board));
    }

    [Fact]
    public async Task A_list_with_cards_is_not_removed_and_the_answer_says_why()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var board = await alice.SeededBoardAsync();
        var backlog = board.Lists.Single(l => l.Name == "Backlog");

        var response = await RemoveAsync(alice, board, backlog.Id);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(
            "\"Backlog\" still has cards. Move or remove them before you remove the list.",
            problem.GetProperty("detail").GetString());
        var after = (await alice.SeededBoardAsync()).Lists.Single(l => l.Id == backlog.Id);
        Assert.Equal(3, after.Cards.Count);
    }

    [Fact]
    public async Task Only_members_can_change_lists()
    {
        var (alice, board) = await NewBoardAsync("A", "B");
        var carol = await app.SignInAsync(Seed.Carol);
        var list = board.Lists[0].Id;

        Assert.Equal(HttpStatusCode.NotFound, (await AddAsync(carol, board, "C")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await RenameAsync(carol, board, list, "C")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await MoveAsync(carol, board, list, ListDirection.Right)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await RemoveAsync(carol, board, list)).StatusCode);
        Assert.Equal(["A", "B"], await NamesAsync(alice, board));
    }

    [Fact]
    public async Task A_list_is_only_reachable_through_its_own_board()
    {
        var (alice, board) = await NewBoardAsync("To do");
        var (_, other) = await NewBoardAsync();

        var response = await RenameAsync(alice, other, board.Lists[0].Id, "Taken over");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(["To do"], await NamesAsync(alice, board));
    }

    private async Task<(ApiSession Session, BoardDetails Board)> NewBoardAsync(params string[] lists)
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var board = await alice.CreateBoardAsync($"Board {Guid.NewGuid():N}");
        foreach (var name in lists)
        {
            (await AddAsync(alice, board, name)).EnsureSuccessStatusCode();
        }

        return (alice, await alice.BoardAsync(board.Id));
    }

    private static Task<HttpResponseMessage> AddAsync(ApiSession session, BoardDetails board, string? name) =>
        session.PostAsync($"/api/boards/{board.Id}/lists", new ListNameRequest(name));

    private static Task<HttpResponseMessage> RenameAsync(ApiSession session, BoardDetails board, Guid listId, string? name) =>
        session.PutAsync($"/api/boards/{board.Id}/lists/{listId}", new ListNameRequest(name));

    private static Task<HttpResponseMessage> MoveAsync(ApiSession session, BoardDetails board, Guid listId, ListDirection direction) =>
        session.PostAsync($"/api/boards/{board.Id}/lists/{listId}/move", new MoveListRequest(direction));

    private static Task<HttpResponseMessage> RemoveAsync(ApiSession session, BoardDetails board, Guid listId) =>
        session.DeleteAsync($"/api/boards/{board.Id}/lists/{listId}");

    private static async Task<IEnumerable<string>> NamesAsync(ApiSession session, BoardDetails board) =>
        (await session.BoardAsync(board.Id)).Lists.Select(l => l.Name);
}
