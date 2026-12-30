using System.Net;
using System.Net.Http.Json;
using TaskBoard.Api.Tests.Infrastructure;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Api.Tests;

public sealed class LiveUpdateTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private readonly CancellationToken cancel = TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_Member_hears_that_another_has_changed_the_Board()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var member = await app.CreateUserAsync();
        var board = await owner.CreateBoardAsync();
        await app.AddMemberAsync(board.Id, member);
        await using var live = await LiveClient.ConnectAsync(app, member);

        await owner.AddListAsync(board.Id);

        Assert.Equal(board.Id, await live.NextAsync());
    }

    [Fact]
    public async Task Every_kind_of_change_reaches_another_Member()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var member = await app.CreateUserAsync();
        var newcomer = await app.CreateUserAsync();
        var board = await owner.CreateBoardAsync();
        await app.AddMemberAsync(board.Id, member);
        await using var live = await LiveClient.ConnectAsync(app, member);
        var api = $"/api/boards/{board.Id}";

        async Task Heard(string change, Task<HttpResponseMessage> request)
        {
            Assert.True((await request).IsSuccessStatusCode, change);
            Assert.True(board.Id == await live.NextAsync(), change);
        }

        async Task<T> HeardOf<T>(Task<T> change)
        {
            var made = await change;
            Assert.Equal(board.Id, await live.NextAsync());
            return made;
        }

        var list = await HeardOf(owner.AddListAsync(board.Id, "First"));
        var second = await HeardOf(owner.AddListAsync(board.Id, "Second"));
        await Heard("rename List", owner.PutAsJsonAsync($"{api}/lists/{list.Id}", new RenameListRequest("Renamed"), cancel));
        await Heard("move List", owner.PostAsJsonAsync($"{api}/lists/{list.Id}/move", new MoveListRequest(ListDirection.Right), cancel));
        var card = await HeardOf(owner.AddCardAsync(board.Id, list.Id));
        await Heard("save Card", owner.SaveCardAsync(board.Id, card.Id, SaveCardRequest.From(card) with { Title = "Saved" }));
        await Heard("move Card", owner.PostAsJsonAsync($"{api}/cards/{card.Id}/move",
            new MoveCardRequest { FromListId = list.Id, ToListId = second.Id, AboveCardId = null }, cancel));
        await Heard("archive Card", owner.ArchiveCardAsync(board.Id, await owner.GetCardAsync(board.Id, card.Id)));
        await Heard("restore Card", owner.RestoreCardAsync(board.Id, card.Id));
        await Heard("add Comment", owner.AddCommentAsync(board.Id, card.Id, "Looks good"));
        var comment = (await owner.GetCommentsAsync(board.Id, card.Id))[0];
        await Heard("delete Comment", owner.DeleteCommentAsync(board.Id, card.Id, comment.Id));
        await Heard("add Label", owner.PostAsJsonAsync($"{api}/labels", new AddLabelRequest("Extra", Enum.GetValues<LabelColor>()[0]), cancel));
        var label = (await owner.GetLabelsAsync(board.Id))[0];
        await Heard("rename Label", owner.RenameLabelAsync(board.Id, label.Id, "Urgent"));
        await Heard("add Member", owner.PostAsJsonAsync($"{api}/members", new AddMemberRequest(newcomer.Email, BoardRole.Editor), cancel));
        await Heard("change role", owner.PutAsJsonAsync($"{api}/members/{newcomer.Id}", new ChangeRoleRequest(BoardRole.Viewer), cancel));
        await Heard("remove Member", owner.DeleteAsync($"{api}/members/{newcomer.Id}", cancel));
        await Heard("remove List", owner.RemoveListAsync(board.Id, list.Id));
        await Heard("delete Board", owner.DeleteAsync(api, cancel));
    }

    [Fact]
    public async Task A_Member_hears_of_their_own_new_role_and_of_Comments_deleted_while_a_Viewer()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (member, memberBrowser) = await app.SignInNewUserAsync();
        var board = await owner.CreateBoardAsync();
        await app.AddMemberAsync(board.Id, member);
        var list = await owner.AddListAsync(board.Id);
        var card = await owner.AddCardAsync(board.Id, list.Id);
        (await owner.SaveCardAsync(board.Id, card.Id, SaveCardRequest.From(card) with { AssigneeIds = [member.Id] }))
            .EnsureSuccessStatusCode();
        (await owner.AddCommentAsync(board.Id, card.Id, "Soon gone")).EnsureSuccessStatusCode();
        var comment = Assert.Single(await owner.GetCommentsAsync(board.Id, card.Id));
        await using var live = await LiveClient.ConnectAsync(app, member);

        (await owner.PutAsJsonAsync($"/api/boards/{board.Id}/members/{member.Id}",
            new ChangeRoleRequest(BoardRole.Viewer), cancel)).EnsureSuccessStatusCode();

        Assert.Equal(board.Id, await live.NextAsync());
        Assert.Empty((await memberBrowser.GetCardAsync(board.Id, card.Id)).AssigneeIds);

        (await owner.DeleteCommentAsync(board.Id, card.Id, comment.Id)).EnsureSuccessStatusCode();

        Assert.Equal(board.Id, await live.NextAsync());
        Assert.Empty(await memberBrowser.GetCommentsAsync(board.Id, card.Id));
        Assert.Equal(0, (await memberBrowser.GetCardAsync(board.Id, card.Id)).CommentCount);
    }

    [Fact]
    public async Task A_User_who_is_not_a_Member_hears_nothing()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (stranger, strangerBrowser) = await app.SignInNewUserAsync();
        var board = await owner.CreateBoardAsync();
        var strangersBoard = await strangerBrowser.CreateBoardAsync();
        await using var live = await LiveClient.ConnectAsync(app, stranger);

        await owner.AddListAsync(board.Id);
        await strangerBrowser.AddListAsync(strangersBoard.Id);

        // Messages arrive in the order sent: had the first been told to the stranger, it would be here.
        Assert.Equal(strangersBoard.Id, await live.NextAsync());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_Member_who_loses_the_Board_hears_of_it_and_nothing_after(bool removed)
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var member = await app.CreateUserAsync();
        var board = await owner.CreateBoardAsync();
        var otherBoard = await owner.CreateBoardAsync();
        await app.AddMemberAsync(board.Id, member);
        await app.AddMemberAsync(otherBoard.Id, member);
        await using var live = await LiveClient.ConnectAsync(app, member);

        var loss = await owner.DeleteAsync(
            removed ? $"/api/boards/{board.Id}/members/{member.Id}" : $"/api/boards/{board.Id}", cancel);
        loss.EnsureSuccessStatusCode();
        Assert.Equal(board.Id, await live.NextAsync());

        if (removed)
            await owner.AddListAsync(board.Id);
        await owner.AddListAsync(otherBoard.Id);
        Assert.Equal(otherBoard.Id, await live.NextAsync());
    }

    [Fact]
    public async Task A_removed_Member_hears_nothing_of_a_change_that_was_on_its_way_when_they_were_removed()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var member = await app.CreateUserAsync();
        var board = await owner.CreateBoardAsync();
        var otherBoard = await owner.CreateBoardAsync();
        await app.AddMemberAsync(board.Id, member);
        await app.AddMemberAsync(otherBoard.Id, member);
        await using var live = await LiveClient.ConnectAsync(app, member);

        // The second starts before the removal is made and ends after it.
        var responses = await app.SendWhileBusyAsync(
            board.Id,
            _ => Task.CompletedTask,
            () => owner.DeleteAsync($"/api/boards/{board.Id}/members/{member.Id}", cancel),
            () => owner.PostAsJsonAsync($"/api/boards/{board.Id}/lists", new AddListRequest("Later"), cancel));

        Assert.All(responses, response => Assert.True(response.IsSuccessStatusCode));
        Assert.Equal(board.Id, await live.NextAsync());
        await owner.AddListAsync(otherBoard.Id);
        Assert.Equal(otherBoard.Id, await live.NextAsync());
    }

    [Fact]
    public async Task A_read_or_a_refused_request_tells_nobody()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (member, memberBrowser) = await app.SignInNewUserAsync();
        var (_, stranger) = await app.SignInNewUserAsync();
        var board = await owner.CreateBoardAsync();
        var otherBoard = await owner.CreateBoardAsync();
        await app.AddMemberAsync(board.Id, member);
        await app.AddMemberAsync(otherBoard.Id, member);
        var list = await owner.AddListAsync(board.Id);
        var card = await owner.AddCardAsync(board.Id, list.Id);
        await using var live = await LiveClient.ConnectAsync(app, member);
        var api = $"/api/boards/{board.Id}";

        async Task Is(HttpStatusCode expected, Task<HttpResponseMessage> request) =>
            Assert.Equal(expected, (await request).StatusCode);

        await Is(HttpStatusCode.OK, owner.GetAsync(api, cancel));
        await Is(HttpStatusCode.BadRequest, owner.PostAsJsonAsync($"{api}/lists", new AddListRequest(" "), cancel));
        // A body that cannot be read, which no endpoint sees.
        await Is(HttpStatusCode.BadRequest, owner.PostAsJsonAsync($"{api}/lists", new { }, cancel));
        await Is(HttpStatusCode.Forbidden, memberBrowser.DeleteAsync(api, cancel));
        await Is(HttpStatusCode.Conflict, owner.PostAsJsonAsync($"{api}/members", new AddMemberRequest(member.Email, BoardRole.Editor), cancel));
        await Is(HttpStatusCode.Conflict,
            owner.SaveCardAsync(board.Id, card.Id, SaveCardRequest.From(card) with { Version = card.Version - 1 }));
        await Is(HttpStatusCode.NotFound, owner.RemoveListAsync(board.Id, Guid.NewGuid()));
        await Is(HttpStatusCode.NotFound, stranger.PostAsJsonAsync($"{api}/lists", new AddListRequest("Mine"), cancel));
        await owner.AddListAsync(otherBoard.Id);

        Assert.Equal(otherBoard.Id, await live.NextAsync());
    }

    [Fact]
    public async Task A_signed_out_connection_is_refused()
    {
        var refused = await Assert.ThrowsAsync<HttpRequestException>(() => LiveClient.ConnectAsync(app, null));

        Assert.Equal(HttpStatusCode.Unauthorized, refused.StatusCode);
    }

    [Fact]
    public async Task Signing_out_tells_the_Users_own_connections_to_check_the_session()
    {
        var (user, browser) = await app.SignInNewUserAsync();
        var (other, otherBrowser) = await app.SignInNewUserAsync();
        var othersBoard = await otherBrowser.CreateBoardAsync();
        await using var live = await LiveClient.ConnectAsync(app, user);
        await using var othersLive = await LiveClient.ConnectAsync(app, other);

        (await browser.DeleteAsync("/api/session", cancel)).EnsureSuccessStatusCode();

        Assert.Null(await live.NextAsync());
        await otherBrowser.AddListAsync(othersBoard.Id);
        Assert.Equal(othersBoard.Id, await othersLive.NextAsync());
    }
}
