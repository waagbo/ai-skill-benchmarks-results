using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Contracts.Boards;
using TaskBoard.Contracts.Lists;
using TaskBoard.IntegrationTests.Infrastructure;
using TaskBoard.Rules.Lists;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Cards;
using TaskBoard.Server.Features.Lists;

namespace TaskBoard.IntegrationTests.Features.Lists;

public class ListTests(TaskBoardApp app)
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_seeded_board_has_its_four_lists_in_order()
    {
        var alice = await app.SignInAsync(TaskBoardApp.Alice);
        var boards = await alice.GetFromJsonAsync<List<BoardSummary>>("/api/boards", Cancel);
        var seeded = boards!.Single(board => board.Name == "Website relaunch");

        Assert.Equal(["Backlog", "In progress", "Review", "Done"], await NamesAsync(alice, seeded.Id));
    }

    [Fact]
    public async Task A_new_board_has_no_lists_and_each_new_list_goes_last()
    {
        var (alice, board) = await NewBoardAsync();
        Assert.Empty(await NamesAsync(alice, board));

        await AddAsync(alice, board, "  First  ");
        await AddAsync(alice, board, "Second");

        Assert.Equal(["First", "Second"], await NamesAsync(alice, board));
    }

    [Fact]
    public async Task A_member_renames_and_reorders_lists()
    {
        var (alice, board) = await NewBoardAsync();
        var first = await AddAsync(alice, board, "First");
        await AddAsync(alice, board, "Second");
        var third = await AddAsync(alice, board, "Third");

        (await alice.PutAsJsonAsync($"/api/boards/{board}/lists/{first.Id}", new RenameListRequest("Renamed"), Cancel)).EnsureSuccessStatusCode();
        (await MoveAsync(alice, board, third.Id, MoveDirection.Left)).EnsureSuccessStatusCode();

        Assert.Equal(["Renamed", "Third", "Second"], await NamesAsync(alice, board));

        (await MoveAsync(alice, board, third.Id, MoveDirection.Right)).EnsureSuccessStatusCode();

        Assert.Equal(["Renamed", "Second", "Third"], await NamesAsync(alice, board));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task A_list_needs_a_name(string? name)
    {
        var (alice, board) = await NewBoardAsync();
        var list = await AddAsync(alice, board, "Kept");

        var added = await alice.PostAsJsonAsync($"/api/boards/{board}/lists", new CreateListRequest(name!), Cancel);
        var renamed = await alice.PutAsJsonAsync($"/api/boards/{board}/lists/{list.Id}", new RenameListRequest(name!), Cancel);

        Assert.Equal(HttpStatusCode.BadRequest, added.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, renamed.StatusCode);
        Assert.Equal(["Kept"], await NamesAsync(alice, board));
    }

    [Fact]
    public async Task A_removed_list_is_hidden_but_kept()
    {
        var (alice, board) = await NewBoardAsync();
        var gone = await AddAsync(alice, board, "Gone");
        await AddAsync(alice, board, "Stays");

        var response = await alice.DeleteAsync($"/api/boards/{board}/lists/{gone.Id}", Cancel);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["Stays"], await NamesAsync(alice, board));
        Assert.Equal(HttpStatusCode.NotFound, (await alice.DeleteAsync($"/api/boards/{board}/lists/{gone.Id}", Cancel)).StatusCode);
        // ADR-0002: the API offers no view of removed Lists, so look in the database.
        await using var scope = app.Services.CreateAsyncScope();
        Assert.NotNull(await scope.ServiceProvider.GetRequiredService<AppDbContext>().Lists.FindAsync([gone.Id], Cancel));
    }

    [Theory]
    [InlineData(false, HttpStatusCode.Conflict)]
    [InlineData(true, HttpStatusCode.NoContent)]
    public async Task Only_cards_that_are_not_archived_keep_a_list(bool archived, HttpStatusCode expected)
    {
        var (alice, board) = await NewBoardAsync();
        var list = await AddAsync(alice, board, "Work");
        // There is no API for Cards yet, so put one there directly.
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            database.Cards.Add(new Card { ListId = list.Id, Title = "A card", Archived = archived });
            await database.SaveChangesAsync(Cancel);
        }

        var response = await alice.DeleteAsync($"/api/boards/{board}/lists/{list.Id}", Cancel);

        Assert.Equal(expected, response.StatusCode);
        if (expected == HttpStatusCode.Conflict)
        {
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Cancel);
            Assert.Contains("cards", problem!.Detail);
            Assert.Equal(["Work"], await NamesAsync(alice, board));
        }
    }

    [Fact]
    public async Task A_list_cannot_be_reached_by_a_non_member_or_through_another_board()
    {
        var (alice, board) = await NewBoardAsync();
        var list = await AddAsync(alice, board, "Private");
        var carol = await app.SignInAsync(TaskBoardApp.Carol);
        var carolsBoard = await CreateBoardAsync(carol);

        foreach (var path in new[] { $"/api/boards/{board}/lists/{list.Id}", $"/api/boards/{carolsBoard}/lists/{list.Id}" })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await carol.PutAsJsonAsync(path, new RenameListRequest("Taken"), Cancel)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await carol.PostAsJsonAsync($"{path}/move", new MoveListRequest(MoveDirection.Left), Cancel)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await carol.DeleteAsync(path, Cancel)).StatusCode);
        }

        var added = await carol.PostAsJsonAsync($"/api/boards/{board}/lists", new CreateListRequest("Intruder"), Cancel);
        Assert.Equal(HttpStatusCode.NotFound, added.StatusCode);
        Assert.Equal(["Private"], await NamesAsync(alice, board));
    }

    [Fact]
    public async Task Lists_added_and_moved_at_the_same_time_never_share_a_position()
    {
        var (alice, board) = await NewBoardAsync();

        var added = await Task.WhenAll(Enumerable.Range(0, 8).Select(number => AddAsync(alice, board, $"List {number}")));
        await AssertDistinctPositionsAsync(board, 8);

        for (var round = 0; round < 5; round++)
        {
            var moves = await Task.WhenAll(added.Select((list, index) =>
                MoveAsync(alice, board, list.Id, index % 2 == 0 ? MoveDirection.Right : MoveDirection.Left)));
            Assert.All(moves, move => Assert.Equal(HttpStatusCode.NoContent, move.StatusCode));
            await AssertDistinctPositionsAsync(board, 8);
        }
    }

    // The API only shows the order, which stays stable when two Lists share a position: look in the database.
    private async Task AssertDistinctPositionsAsync(Guid board, int count)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var positions = await database.ListsOf(board).Select(list => list.Position).ToListAsync(Cancel);
        Assert.Equal(Enumerable.Range(0, count), positions);
    }

    private async Task<(HttpClient Alice, Guid Board)> NewBoardAsync()
    {
        var alice = await app.SignInAsync(TaskBoardApp.Alice);
        return (alice, await CreateBoardAsync(alice));
    }

    private static async Task<Guid> CreateBoardAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/boards", new CreateBoardRequest($"Lists {Guid.NewGuid():N}"), Cancel);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<BoardSummary>(Cancel))!.Id;
    }

    private static async Task<ListSummary> AddAsync(HttpClient client, Guid board, string name)
    {
        var response = await client.PostAsJsonAsync($"/api/boards/{board}/lists", new CreateListRequest(name), Cancel);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ListSummary>(Cancel))!;
    }

    private static Task<HttpResponseMessage> MoveAsync(HttpClient client, Guid board, Guid list, MoveDirection direction) =>
        client.PostAsJsonAsync($"/api/boards/{board}/lists/{list}/move", new MoveListRequest(direction), Cancel);

    private static async Task<IEnumerable<string>> NamesAsync(HttpClient client, Guid board) =>
        (await client.GetFromJsonAsync<BoardDetail>($"/api/boards/{board}", Cancel))!.Lists.Select(list => list.Name);
}
