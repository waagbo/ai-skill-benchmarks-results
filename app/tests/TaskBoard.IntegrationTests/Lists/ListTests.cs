using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts.Boards;
using TaskBoard.Contracts.Lists;
using TaskBoard.IntegrationTests.Support;

namespace TaskBoard.IntegrationTests.Lists;

// The tests of this class share one board and leave their lists on it, so each looks only at what it made.
public class ListTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task A_new_list_appears_on_the_right_without_cards()
    {
        using var bob = await app.SignedInAsync(SeedUsers.Bob);
        var boardId = await bob.SeededBoardIdAsync();

        using var response = await bob.PostAsync(ApiRoutes.ListsOf(boardId), new AddListRequest("Blocked"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var added = await response.Content.ReadFromJsonAsync<ListDetails>(Cancel);
        var last = (await bob.ReadBoardAsync(boardId)).Lists[^1];
        Assert.Equal((added!.Id, "Blocked"), (last.Id, last.Name));
        Assert.Empty(last.Cards);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task A_list_needs_a_name(string? name)
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var boardId = await alice.SeededBoardIdAsync();

        using var response = await alice.PostAsync(ApiRoutes.ListsOf(boardId), new AddListRequest(name!));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain(
            (await alice.ReadBoardAsync(boardId)).Lists,
            list => string.IsNullOrWhiteSpace(list.Name));
    }

    [Fact]
    public async Task A_renamed_list_keeps_its_place()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var boardId = await alice.SeededBoardIdAsync();
        var listId = (await alice.AddListAsync(boardId, "Ideas")).Id;
        await alice.AddListAsync(boardId, "After ideas");

        using var response = await RenameAsync(alice, boardId, listId, "Someday");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(
            ["Someday", "After ideas"],
            (await alice.ReadBoardAsync(boardId)).Lists[^2..].Select(list => list.Name));
    }

    [Fact]
    public async Task A_rename_to_an_empty_name_is_refused()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var boardId = await alice.SeededBoardIdAsync();
        var listId = (await alice.AddListAsync(boardId, "Keep this name")).Id;

        using var response = await RenameAsync(alice, boardId, listId, " ");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "Keep this name",
            (await alice.ReadBoardAsync(boardId)).Lists.Single(list => list.Id == listId).Name);
    }

    [Theory]
    [InlineData(ListDirection.Left, "A, C, B")]
    [InlineData(ListDirection.Right, "B, A, C")]
    public async Task A_list_changes_places_with_its_neighbour(ListDirection direction, string expected)
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var boardId = await alice.SeededBoardIdAsync();
        var ids = new[]
        {
            (await alice.AddListAsync(boardId, "A")).Id,
            (await alice.AddListAsync(boardId, "B")).Id,
            (await alice.AddListAsync(boardId, "C")).Id,
        };

        // Left moves the last one, right the first one.
        var moved = direction == ListDirection.Left ? ids[2] : ids[0];
        using var response = await MoveAsync(alice, boardId, moved, direction);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var lists = (await alice.ReadBoardAsync(boardId)).Lists[^3..];
        Assert.Equal(expected, string.Join(", ", lists.Select(list => list.Name)));
    }

    [Fact]
    public async Task A_list_at_the_edge_stays_where_it_is()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var boardId = await alice.SeededBoardIdAsync();
        await alice.AddListAsync(boardId, "Rightmost");
        var before = (await alice.ReadBoardAsync(boardId)).Lists.Select(list => list.Id).ToArray();

        using var right = await MoveAsync(alice, boardId, before[^1], ListDirection.Right);
        using var left = await MoveAsync(alice, boardId, before[0], ListDirection.Left);

        Assert.Equal(HttpStatusCode.NoContent, right.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, left.StatusCode);
        Assert.Equal(before, (await alice.ReadBoardAsync(boardId)).Lists.Select(list => list.Id));
    }

    [Fact]
    public async Task Moves_made_at_the_same_time_are_applied_one_after_the_other()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        using var bob = await app.SignedInAsync(SeedUsers.Bob);
        var boardId = await alice.SeededBoardIdAsync();
        var moved = (await alice.AddListAsync(boardId, "Runner")).Id;
        for (var i = 0; i < 8; i++)
        {
            await alice.AddListAsync(boardId, $"Hurdle {i}");
        }

        // One token each before the parallel requests, or they overwrite each other's cookie.
        await alice.GetAsync(ApiRoutes.AntiforgeryToken);
        await bob.GetAsync(ApiRoutes.AntiforgeryToken);
        var responses = await Task.WhenAll(Enumerable.Range(0, 8)
            .Select(i => MoveAsync(i % 2 == 0 ? alice : bob, boardId, moved, ListDirection.Right)));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.NoContent, response.StatusCode));
        Assert.Equal("Runner", (await alice.ReadBoardAsync(boardId)).Lists[^1].Name);
    }

    [Fact]
    public async Task A_list_without_cards_can_be_removed()
    {
        using var bob = await app.SignedInAsync(SeedUsers.Bob);
        var boardId = await bob.SeededBoardIdAsync();
        var listId = (await bob.AddListAsync(boardId, "Mistake")).Id;

        using var response = await bob.SendAsync(HttpMethod.Delete, ApiRoutes.ListById(boardId, listId));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.DoesNotContain((await bob.ReadBoardAsync(boardId)).Lists, list => list.Id == listId);
        using var renamed = await RenameAsync(bob, boardId, listId, "Back again");
        Assert.Equal(HttpStatusCode.NotFound, renamed.StatusCode);
    }

    [Fact]
    public async Task A_list_with_cards_cannot_be_removed()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var boardId = await alice.SeededBoardIdAsync();
        var backlog = (await alice.ReadBoardAsync(boardId)).Lists.Single(list => list.Name == "Backlog");

        using var response = await alice.SendAsync(HttpMethod.Delete, ApiRoutes.ListById(boardId, backlog.Id));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var kept = (await alice.ReadBoardAsync(boardId)).Lists.Single(list => list.Id == backlog.Id);
        Assert.Equal(backlog.Cards.Select(card => card.Id), kept.Cards.Select(card => card.Id));
    }

    [Fact]
    public async Task A_non_member_is_refused_every_list_operation()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var boardId = await alice.SeededBoardIdAsync();
        await alice.AddListAsync(boardId, "Theirs");
        var listId = (await alice.AddListAsync(boardId, "Also theirs")).Id;
        var before = Names(await alice.ReadBoardAsync(boardId));
        using var carol = await app.SignedInAsync(SeedUsers.Carol);

        HttpResponseMessage[] responses =
        [
            await carol.PostAsync(ApiRoutes.ListsOf(boardId), new AddListRequest("Intruder")),
            await RenameAsync(carol, boardId, listId, "Intruder"),
            await MoveAsync(carol, boardId, listId, ListDirection.Left),
            await carol.SendAsync(HttpMethod.Delete, ApiRoutes.ListById(boardId, listId)),
        ];

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.NotFound, response.StatusCode));
        Assert.Equal(before, Names(await alice.ReadBoardAsync(boardId)));
    }

    [Fact]
    public async Task A_list_is_reached_only_through_its_own_board()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var boardId = await alice.SeededBoardIdAsync();
        using var created = await alice.PostAsync(ApiRoutes.Boards, new CreateBoardRequest("Elsewhere"));
        var otherId = (await created.Content.ReadFromJsonAsync<BoardSummary>(Cancel))!.Id;
        var listId = (await alice.AddListAsync(otherId, "Over there")).Id;

        HttpResponseMessage[] responses =
        [
            await RenameAsync(alice, boardId, listId, "Here"),
            await MoveAsync(alice, boardId, listId, ListDirection.Left),
            await alice.SendAsync(HttpMethod.Delete, ApiRoutes.ListById(boardId, listId)),
        ];

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.NotFound, response.StatusCode));
        Assert.Equal(["Over there"], Names(await alice.ReadBoardAsync(otherId)));
    }

    private static string[] Names(BoardDetails board) => board.Lists.Select(list => list.Name).ToArray();

    private static Task<HttpResponseMessage> MoveAsync(Browser member, Guid boardId, Guid listId, ListDirection direction) =>
        member.PostAsync(ApiRoutes.ListMoveById(boardId, listId), new MoveListRequest(direction));

    private static Task<HttpResponseMessage> RenameAsync(Browser member, Guid boardId, Guid listId, string name) =>
        member.SendAsync(HttpMethod.Put, ApiRoutes.ListById(boardId, listId), new RenameListRequest(name));
}
