using System.Net;
using System.Net.Http.Json;
using Npgsql;
using TaskBoard.Api.Tests.Infrastructure;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Api.Tests;

/// <summary>Who is signalled when a Board changes, and when.</summary>
public sealed class LiveUpdateTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private readonly CancellationToken cancel = TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_change_to_a_Board_signals_its_Members_and_nobody_else()
    {
        var (owner, browser) = await app.SignInNewUserAsync();
        var member = await app.CreateUserAsync();
        var board = (await browser.CreateBoardAsync()).Id;
        await app.AddMemberAsync(board, member);
        await using var owners = await Listener.ConnectAsync(app, owner);
        await using var members = await Listener.ConnectAsync(app, member);
        await using var strangers = await Listener.ConnectAsync(app, await app.CreateUserAsync());

        await browser.AddListAsync(board, "To do");

        Assert.Equal([board], await owners.HeardAsync());
        Assert.Equal([board], await members.HeardAsync());
        Assert.Empty(await strangers.HeardAsync());
    }

    [Fact]
    public async Task A_removed_Member_is_signalled_about_the_removal_and_no_more()
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var member = await app.CreateUserAsync();
        var board = (await browser.CreateBoardAsync()).Id;
        await app.AddMemberAsync(board, member);
        await using var members = await Listener.ConnectAsync(app, member);

        (await browser.DeleteAsync($"/api/boards/{board}/members/{member.Id}", cancel)).EnsureSuccessStatusCode();
        Assert.Equal([board], await members.HeardAsync());

        await browser.AddListAsync(board, "After they left");
        Assert.Empty(await members.HeardAsync());
    }

    [Fact]
    public async Task The_Members_of_a_Deleted_board_hear_of_the_deletion()
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var member = await app.CreateUserAsync();
        var board = (await browser.CreateBoardAsync()).Id;
        await app.AddMemberAsync(board, member);
        await using var members = await Listener.ConnectAsync(app, member);

        (await browser.DeleteAsync($"/api/boards/{board}", cancel)).EnsureSuccessStatusCode();

        Assert.Equal([board], await members.HeardAsync());
    }

    [Fact]
    public async Task Someone_added_to_a_Board_is_signalled()
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var added = await app.CreateUserAsync();
        var board = (await browser.CreateBoardAsync()).Id;
        await using var listener = await Listener.ConnectAsync(app, added);

        (await browser.PostAsJsonAsync($"/api/boards/{board}/members", new AddMemberRequest(added.Email, BoardRole.Editor), cancel))
            .EnsureSuccessStatusCode();

        Assert.Equal([board], await listener.HeardAsync());
    }

    [Fact]
    public async Task A_refused_request_signals_nothing()
    {
        var (owner, browser) = await app.SignInNewUserAsync();
        var (member, members) = await app.SignInNewUserAsync();
        var (_, stranger) = await app.SignInNewUserAsync();
        var board = (await browser.CreateBoardAsync()).Id;
        await app.AddMemberAsync(board, member);
        var (viewer, viewers) = await app.SignInNewUserAsync();
        await app.AddMemberAsync(board, viewer, BoardRole.Viewer);
        var list = (await browser.AddListAsync(board, "To do")).Id;
        await browser.AddCardAsync(board, list);
        await using var listener = await Listener.ConnectAsync(app, owner);

        HttpStatusCode[] refused =
        [
            (await browser.PostAsJsonAsync($"/api/boards/{board}/lists", new AddListRequest(" "), cancel)).StatusCode,
            (await browser.PostAsync($"/api/boards/{board}/cards/{Guid.NewGuid()}/restore", null, cancel)).StatusCode,
            (await browser.RemoveListAsync(board, list)).StatusCode, // It still has a Card.
            (await members.DeleteAsync($"/api/boards/{board}", cancel)).StatusCode,
            (await stranger.DeleteAsync($"/api/boards/{board}", cancel)).StatusCode,
            (await viewers.PostAsJsonAsync($"/api/boards/{board}/lists", new AddListRequest("Mine"), cancel)).StatusCode,
        ];
        // A read is no change either.
        (await browser.GetAsync($"/api/boards/{board}", cancel)).EnsureSuccessStatusCode();

        Assert.Equal(
            [
                HttpStatusCode.BadRequest, HttpStatusCode.NotFound, HttpStatusCode.Conflict,
                HttpStatusCode.Forbidden, HttpStatusCode.NotFound, HttpStatusCode.Forbidden,
            ],
            refused);
        Assert.Empty(await listener.HeardAsync());
    }

    /// <summary>So a signal is sent once the change is committed, and only then.</summary>
    [Fact]
    public async Task A_change_that_cannot_be_committed_signals_nothing()
    {
        var (owner, browser) = await app.SignInNewUserAsync();
        var board = (await browser.CreateBoardAsync()).Id;
        await using var listener = await Listener.ConnectAsync(app, owner);
        // A deferred trigger runs at the commit, after the endpoint has succeeded.
        await using var connection = new NpgsqlConnection(app.ConnectionString);
        await connection.OpenAsync(cancel);
        await using var trigger = new NpgsqlCommand($"""
            CREATE FUNCTION no_commit() RETURNS trigger LANGUAGE plpgsql AS 'BEGIN RAISE ''not today''; END';
            CREATE CONSTRAINT TRIGGER no_commit AFTER INSERT ON "Lists" DEFERRABLE INITIALLY DEFERRED
                FOR EACH ROW WHEN (NEW."BoardId" = '{board}') EXECUTE FUNCTION no_commit();
            """, connection);
        await trigger.ExecuteNonQueryAsync(cancel);

        await Assert.ThrowsAnyAsync<Exception>(() => browser.AddListAsync(board, "To do"));

        Assert.Empty(await listener.HeardAsync());
    }

    [Fact]
    public async Task The_live_connection_needs_the_sign_in_cookie()
    {
        await using var signedOut = Listener.Connection(app, cookie: null);

        var refusal = await Assert.ThrowsAsync<HttpRequestException>(() => signedOut.StartAsync(cancel));

        Assert.Equal(HttpStatusCode.Unauthorized, refusal.StatusCode);
    }

    [Fact]
    public async Task Each_kind_of_change_to_a_Board_signals_its_Members()
    {
        var (owner, browser) = await app.SignInNewUserAsync();
        var board = (await browser.CreateBoardAsync()).Id;
        var list = (await browser.AddListAsync(board, "To do")).Id;
        var card = await browser.AddCardAsync(board, list);
        var label = (await browser.GetLabelsAsync(board))[0].Id;
        var member = await app.CreateUserAsync();
        await app.AddMemberAsync(board, member);
        var at = $"/api/boards/{board}";
        await using var listener = await Listener.ConnectAsync(app, owner);
        var changes = new Dictionary<string, Func<Task<HttpResponseMessage>>>
        {
            ["add a List"] = () => browser.PostAsJsonAsync($"{at}/lists", new AddListRequest("Done"), cancel),
            ["rename a List"] = () =>
                browser.PutAsJsonAsync($"{at}/lists/{list}", new RenameListRequest("Doing"), cancel),
            ["move a List"] = () => browser.PostAsJsonAsync(
                $"{at}/lists/{list}/move", new MoveListRequest(ListDirection.Right), cancel),
            ["add a Card"] = () =>
                browser.PostAsJsonAsync($"{at}/lists/{list}/cards", new AddCardRequest("Another"), cancel),
            ["save a Card"] = () =>
                browser.SaveCardAsync(board, card.Id, SaveCardRequest.From(card) with { Title = "Renamed" }),
            ["move a Card"] = () => browser.PostAsJsonAsync(
                $"{at}/cards/{card.Id}/move",
                new MoveCardRequest { FromListId = list, ToListId = list, AboveCardId = null }, cancel),
            ["archive a Card"] = async () => await browser.PostAsJsonAsync(
                $"{at}/cards/{card.Id}/archive",
                new ArchiveCardRequest { Version = (await browser.GetCardAsync(board, card.Id)).Version }, cancel),
            ["restore a Card"] = () => browser.PostAsync($"{at}/cards/{card.Id}/restore", null, cancel),
            ["add a Label"] = () =>
                browser.PostAsJsonAsync($"{at}/labels", new AddLabelRequest("Urgent", LabelColor.Orange), cancel),
            ["rename a Label"] = () => browser.RenameLabelAsync(board, label, "Soon"),
            ["write a Comment"] = () => browser.PostCommentAsync(board, card.Id, "Said"),
            ["delete a Comment"] = async () =>
            {
                var comment = await browser.AddCommentAsync(board, card.Id);
                await listener.HeardAsync(); // Writing it was heard above.
                return await browser.DeleteCommentAsync(board, card.Id, comment.Id);
            },
            ["change a Member's role"] = () => browser.PutAsJsonAsync(
                $"{at}/members/{member.Id}", new ChangeRoleRequest(BoardRole.Viewer), cancel),
            ["remove a List"] = async () =>
            {
                var empty = (await browser.AddListAsync(board, "Empty")).Id;
                await listener.HeardAsync(); // Adding it was heard above.
                return await browser.RemoveListAsync(board, empty);
            },
        };

        foreach (var (what, change) in changes)
        {
            var response = await change();
            Assert.True(response.IsSuccessStatusCode, $"{what}: {(int)response.StatusCode}");
            Assert.True((await listener.HeardAsync()).SequenceEqual([board]), $"{what}: not signalled once");
        }
    }
}
