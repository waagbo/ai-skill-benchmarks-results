using System.Net;
using System.Net.Http.Json;
using TaskBoard.Api.Tests.Infrastructure;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Api.Tests;

public sealed class ListTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private readonly CancellationToken cancel = TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_new_Board_has_no_Lists()
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var board = await browser.CreateBoardAsync();

        Assert.Empty(await browser.GetListsAsync(board.Id));
    }

    [Fact]
    public async Task A_Member_adds_Lists_and_each_becomes_the_last_one()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (user, member) = await app.SignInNewUserAsync();
        var board = await owner.CreateBoardAsync();
        await app.AddMemberAsync(board.Id, user);

        var response = await member.PostAsJsonAsync(
            $"/api/boards/{board.Id}/lists", new AddListRequest("To do"), cancel);
        await member.AddListAsync(board.Id, "Doing");
        await owner.AddListAsync(board.Id, "Done");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(["To do", "Doing", "Done"], (await owner.GetListsAsync(board.Id)).Select(list => list.Name));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task A_List_without_a_name_is_refused(string? name)
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var board = await browser.CreateBoardAsync();

        var response = await browser.PostAsJsonAsync($"/api/boards/{board.Id}/lists", new { name }, cancel);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(await browser.GetListsAsync(board.Id));
    }

    [Fact]
    public async Task A_List_name_is_at_most_200_characters_not_counting_spaces_around_it()
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var board = await browser.CreateBoardAsync();
        var longest = new string('a', 200);

        var tooLong = await browser.PostAsJsonAsync(
            $"/api/boards/{board.Id}/lists", new AddListRequest(longest + "a"), cancel);
        await browser.AddListAsync(board.Id, $"  {longest} ");

        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        Assert.Equal([longest], (await browser.GetListsAsync(board.Id)).Select(list => list.Name));
    }

    [Fact]
    public async Task A_Member_renames_a_List_and_it_keeps_its_place()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (user, member) = await app.SignInNewUserAsync();
        var board = await owner.CreateBoardAsync();
        await app.AddMemberAsync(board.Id, user);
        await owner.AddListAsync(board.Id, "To do");
        var doing = await owner.AddListAsync(board.Id, "Doing");
        await owner.AddListAsync(board.Id, "Done");

        var response = await member.PutAsJsonAsync(
            $"/api/boards/{board.Id}/lists/{doing.Id}", new RenameListRequest("  In progress "), cancel);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var lists = await owner.GetListsAsync(board.Id);
        Assert.Equal(["To do", "In progress", "Done"], lists.Select(list => list.Name));
        Assert.Equal(doing.Id, lists[1].Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("201")]
    public async Task A_List_cannot_be_renamed_to_no_name_or_one_that_is_too_long(string? name)
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var board = await browser.CreateBoardAsync();
        var list = await browser.AddListAsync(board.Id, "Kept");

        var response = await browser.PutAsJsonAsync(
            $"/api/boards/{board.Id}/lists/{list.Id}",
            new { name = name == "201" ? new string('a', 201) : name },
            cancel);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal([list], await browser.GetListsAsync(board.Id));
    }

    [Fact]
    public async Task A_Member_moves_a_List_left_or_right()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (user, member) = await app.SignInNewUserAsync();
        var board = await owner.CreateBoardAsync();
        await app.AddMemberAsync(board.Id, user);
        await owner.AddListAsync(board.Id, "A");
        var b = await owner.AddListAsync(board.Id, "B");
        await owner.AddListAsync(board.Id, "C");

        var left = await MoveAsync(member, board.Id, b.Id, ListDirection.Left);
        var afterLeft = await owner.GetListsAsync(board.Id);
        await MoveAsync(member, board.Id, b.Id, ListDirection.Right);
        await MoveAsync(member, board.Id, b.Id, ListDirection.Right);
        var afterRight = await owner.GetListsAsync(board.Id);

        Assert.Equal(HttpStatusCode.NoContent, left.StatusCode);
        Assert.Equal(["B", "A", "C"], afterLeft.Select(list => list.Name));
        Assert.Equal(["A", "C", "B"], afterRight.Select(list => list.Name));
    }

    [Fact]
    public async Task Moving_a_List_past_either_end_leaves_the_order_as_it_is()
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var board = await browser.CreateBoardAsync();
        var first = await browser.AddListAsync(board.Id, "A");
        var last = await browser.AddListAsync(board.Id, "B");

        var left = await MoveAsync(browser, board.Id, first.Id, ListDirection.Left);
        var right = await MoveAsync(browser, board.Id, last.Id, ListDirection.Right);

        Assert.Equal(HttpStatusCode.NoContent, left.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, right.StatusCode);
        Assert.Equal([first, last], await browser.GetListsAsync(board.Id));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(null)]
    public async Task A_move_that_is_neither_left_nor_right_is_refused(int? direction)
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var board = await browser.CreateBoardAsync();
        var first = await browser.AddListAsync(board.Id, "A");
        var last = await browser.AddListAsync(board.Id, "B");

        var response = await browser.PostAsJsonAsync(
            $"/api/boards/{board.Id}/lists/{first.Id}/move", new { direction }, cancel);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal([first, last], await browser.GetListsAsync(board.Id));
    }

    [Fact]
    public async Task Lists_moved_or_added_at_the_same_moment_each_get_a_position_of_their_own()
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var board = await browser.CreateBoardAsync();
        List<BoardListDto> lists = [];
        foreach (var name in new[] { "A", "B", "C", "D" })
            lists.Add(await browser.AddListAsync(board.Id, name));

        for (var round = 0; round < 10; round++)
        {
            await Task.WhenAll(
                MoveAsync(browser, board.Id, lists[1].Id, ListDirection.Left),
                MoveAsync(browser, board.Id, lists[2].Id, ListDirection.Left),
                MoveAsync(browser, board.Id, lists[0].Id, ListDirection.Right),
                MoveAsync(browser, board.Id, lists[3].Id, ListDirection.Left),
                browser.PostAsJsonAsync($"/api/boards/{board.Id}/lists", new AddListRequest($"E{round}"), cancel));

            await app.AssertPositionsDifferAsync(board.Id);
        }
    }

    private Task<HttpResponseMessage> MoveAsync(HttpClient browser, Guid boardId, Guid listId, ListDirection direction) =>
        browser.PostAsJsonAsync($"/api/boards/{boardId}/lists/{listId}/move", new MoveListRequest(direction), cancel);

    [Fact]
    public async Task A_non_Member_can_neither_see_nor_change_the_Lists()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (_, stranger) = await app.SignInNewUserAsync();
        var board = await owner.CreateBoardAsync();
        var first = await owner.AddListAsync(board.Id, "A");
        var second = await owner.AddListAsync(board.Id, "B");
        var path = $"/api/boards/{board.Id}";

        HttpResponseMessage[] answers =
        [
            await stranger.GetAsync(path, cancel),
            await stranger.PostAsJsonAsync($"{path}/lists", new AddListRequest("Mine"), cancel),
            await stranger.PutAsJsonAsync($"{path}/lists/{first.Id}", new RenameListRequest("Mine"), cancel),
            await MoveAsync(stranger, board.Id, second.Id, ListDirection.Left),
        ];

        Assert.All(answers, answer => Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode));
        Assert.Equal([first, second], await owner.GetListsAsync(board.Id));
    }

    [Fact]
    public async Task A_List_of_another_Board_cannot_be_changed_through_ones_own()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (_, other) = await app.SignInNewUserAsync();
        var theirs = await owner.CreateBoardAsync();
        var first = await owner.AddListAsync(theirs.Id, "A");
        var second = await owner.AddListAsync(theirs.Id, "B");
        var own = await other.CreateBoardAsync();
        await other.AddListAsync(own.Id);

        var renamed = await other.PutAsJsonAsync(
            $"/api/boards/{own.Id}/lists/{first.Id}", new RenameListRequest("Mine"), cancel);
        var moved = await MoveAsync(other, own.Id, second.Id, ListDirection.Left);

        Assert.Equal(HttpStatusCode.NotFound, renamed.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, moved.StatusCode);
        Assert.Equal([first, second], await owner.GetListsAsync(theirs.Id));
    }
}
