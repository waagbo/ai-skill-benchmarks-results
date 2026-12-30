using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts;
using TaskBoard.Rules;

namespace TaskBoard.Api.Tests;

public sealed class ListTests(AppFactory app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Website_relaunch_is_seeded_with_four_Lists_in_order()
    {
        var client = await app.SignedInClientAsync("bob@example.test");
        var seeded = Assert.Single(await client.ListBoardsAsync(), board => board.Name == "Website relaunch");

        Assert.Equal(["Backlog", "In progress", "Review", "Done"], await client.ListNamesAsync(seeded.Id));
    }

    [Fact]
    public async Task A_new_List_goes_last_and_its_name_is_trimmed()
    {
        var (client, board) = await NewBoardAsync();
        Assert.Empty(await client.ListNamesAsync(board));

        await client.AddListAsync(board, "To do");
        var response = await client.PostListAsync(board, "  Doing ");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("Doing", (await response.Content.ReadFromJsonAsync<ListView>(Ct))!.Name);
        Assert.Equal(["To do", "Doing"], await client.ListNamesAsync(board));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData(201)]
    public async Task A_List_name_that_is_empty_or_too_long_is_refused(object? nameOrLength)
    {
        var name = nameOrLength is int length ? new string('a', length) : (string?)nameOrLength;
        var (client, board) = await NewBoardAsync();

        var response = await client.PostListAsync(board, name);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(Names.Problem(name), await response.DetailAsync());
        Assert.Empty(await client.ListNamesAsync(board));
    }

    [Fact]
    public async Task A_name_already_used_on_the_Board_is_refused_whatever_its_case()
    {
        var (client, board) = await NewBoardAsync();
        await client.AddListAsync(board, "Review");

        var response = await client.PostListAsync(board, " REVIEW ");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("This Board already has a List with that name.", await response.DetailAsync());
        Assert.Equal(["Review"], await client.ListNamesAsync(board));
    }

    [Fact]
    public async Task Another_Board_may_use_the_same_name()
    {
        var (client, board) = await NewBoardAsync();
        var other = (await client.CreateBoardAsync()).Id;
        await client.AddListAsync(board, "Review");

        await client.AddListAsync(other, "Review");

        Assert.Equal(["Review"], await client.ListNamesAsync(other));
    }

    [Fact]
    public async Task Of_two_adds_of_one_name_at_the_same_moment_only_one_succeeds()
    {
        var (client, board) = await NewBoardAsync();

        // Several names, because a single race can easily be missed.
        for (var round = 0; round < 10; round++)
        {
            var responses = await Task.WhenAll(
                client.PostListAsync(board, $"List {round}"), client.PostListAsync(board, $"list {round}"));

            Assert.Equal(
                [HttpStatusCode.Created, HttpStatusCode.Conflict],
                responses.Select(response => response.StatusCode).Order());
        }

        Assert.Equal(10, (await client.ListNamesAsync(board)).Count());
    }

    [Theory]
    [InlineData("  Code review ", "Code review")]
    [InlineData("REVIEW", "REVIEW")]
    public async Task A_renamed_List_keeps_its_place(string newName, string stored)
    {
        var (client, board) = await NewBoardAsync();
        await client.AddListAsync(board, "To do");
        var review = await client.AddListAsync(board, "Review");
        await client.AddListAsync(board, "Done");

        var response = await client.RenameListAsync(board, review.Id, newName);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["To do", stored, "Done"], await client.ListNamesAsync(board));
    }

    [Theory]
    [InlineData("   ", HttpStatusCode.BadRequest, "Enter a name.")]
    [InlineData("to do", HttpStatusCode.Conflict, "This Board already has a List with that name.")]
    public async Task A_refused_rename_changes_nothing(string newName, HttpStatusCode status, string message)
    {
        var (client, board) = await NewBoardAsync();
        await client.AddListAsync(board, "To do");
        var review = await client.AddListAsync(board, "Review");

        var response = await client.RenameListAsync(board, review.Id, newName);

        Assert.Equal(status, response.StatusCode);
        Assert.Equal(message, await response.DetailAsync());
        Assert.Equal(["To do", "Review"], await client.ListNamesAsync(board));
    }

    [Fact]
    public async Task A_List_cannot_be_renamed_through_another_Board_or_by_a_non_Member()
    {
        var (owner, board) = await NewBoardAsync();
        var list = await owner.AddListAsync(board, "Review");
        var (outsider, othersBoard) = await NewBoardAsync();
        var ownOtherBoard = (await owner.CreateBoardAsync()).Id;

        HttpResponseMessage[] responses =
        [
            await outsider.RenameListAsync(board, list.Id, "Taken over"),
            await outsider.RenameListAsync(othersBoard, list.Id, "Taken over"),
            await owner.RenameListAsync(ownOtherBoard, list.Id, "Taken over"),
            await outsider.PostListAsync(board, "Intruder"),
        ];

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.NotFound, response.StatusCode));
        Assert.Equal(["Review"], await owner.ListNamesAsync(board));
    }

    [Fact]
    public async Task A_List_moves_one_step_left_or_right()
    {
        var (client, board) = await NewBoardAsync();
        await client.AddListAsync(board, "To do");
        await client.AddListAsync(board, "Doing");
        var done = await client.AddListAsync(board, "Done");

        var response = await client.MoveListAsync(board, done.Id, ListDirection.Left);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["To do", "Done", "Doing"], await client.ListNamesAsync(board));

        await client.MoveListAsync(board, done.Id, ListDirection.Left);
        Assert.Equal(["Done", "To do", "Doing"], await client.ListNamesAsync(board));

        await client.MoveListAsync(board, done.Id, ListDirection.Right);
        Assert.Equal(["To do", "Done", "Doing"], await client.ListNamesAsync(board));

        // A List added after moving still goes last.
        await client.AddListAsync(board, "Later");
        Assert.Equal(["To do", "Done", "Doing", "Later"], await client.ListNamesAsync(board));
    }

    [Fact]
    public async Task Moving_past_the_end_of_the_Board_changes_nothing()
    {
        var (client, board) = await NewBoardAsync();
        var first = await client.AddListAsync(board, "To do");
        var last = await client.AddListAsync(board, "Done");

        var left = await client.MoveListAsync(board, first.Id, ListDirection.Left);
        var right = await client.MoveListAsync(board, last.Id, ListDirection.Right);

        Assert.Equal(HttpStatusCode.NoContent, left.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, right.StatusCode);
        Assert.Equal(["To do", "Done"], await client.ListNamesAsync(board));
    }

    [Fact]
    public async Task A_direction_that_does_not_exist_is_refused()
    {
        var (client, board) = await NewBoardAsync();
        var list = await client.AddListAsync(board, "To do");

        var response = await client.MoveListAsync(board, list.Id, (ListDirection)7);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_List_cannot_be_moved_through_another_Board_or_by_a_non_Member()
    {
        var (owner, board) = await NewBoardAsync();
        await owner.AddListAsync(board, "To do");
        var done = await owner.AddListAsync(board, "Done");
        var (outsider, othersBoard) = await NewBoardAsync();

        var direct = await outsider.MoveListAsync(board, done.Id, ListDirection.Left);
        var throughOwnBoard = await outsider.MoveListAsync(othersBoard, done.Id, ListDirection.Left);

        Assert.Equal(HttpStatusCode.NotFound, direct.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, throughOwnBoard.StatusCode);
        Assert.Equal(["To do", "Done"], await owner.ListNamesAsync(board));
    }

    private async Task<(HttpClient Client, Guid BoardId)> NewBoardAsync()
    {
        var client = await app.SignedInClientAsync(await app.CreateUserAsync());
        return (client, (await client.CreateBoardAsync()).Id);
    }
}
