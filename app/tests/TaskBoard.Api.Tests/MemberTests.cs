using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using TaskBoard.Api.Tests.Infrastructure;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Api.Tests;

public sealed class MemberTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private readonly CancellationToken cancel = TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_Owner_adds_a_User_by_email_who_then_sees_the_Board()
    {
        var (_, owner) = await app.SignInNewUserAsync("Dana Ek");
        var (user, browser) = await app.SignInNewUserAsync("Adam Ahl");
        var board = await owner.CreateBoardAsync("Shared");

        var response = await AddAsync(owner, board.Id, user.Email);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal([board], (await browser.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);
        Assert.Equal(
            [("Adam Ahl", BoardRole.Editor), ("Dana Ek", BoardRole.Owner)],
            (await MembersAsync(browser, board.Id)).Select(m => (m.Name, m.Role)));
    }

    [Fact]
    public async Task The_email_is_matched_ignoring_case_and_surrounding_spaces()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var user = await app.CreateUserAsync();
        var board = await owner.CreateBoardAsync();

        var response = await AddAsync(owner, board.Id, $"  {user.Email.ToUpperInvariant()} ");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Contains(user.Id, (await MembersAsync(owner, board.Id)).Select(m => m.UserId));
    }

    [Theory]
    [InlineData(BoardRole.Editor)]
    [InlineData(BoardRole.Viewer)]
    public async Task The_Owner_chooses_the_role_of_a_User_they_add_and_every_Member_sees_it(BoardRole role)
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (user, browser) = await app.SignInNewUserAsync();
        var board = await owner.CreateBoardAsync();

        (await AddAsync(owner, board.Id, user.Email, role)).EnsureSuccessStatusCode();

        Assert.Equal(
            [(user.Id, role)],
            (await MembersAsync(browser, board.Id)).Where(m => m.Role != BoardRole.Owner).Select(m => (m.UserId, m.Role)));
    }

    [Theory]
    [InlineData(BoardRole.Owner)]
    [InlineData((BoardRole)17)]
    public async Task Nobody_can_be_added_as_anything_but_Editor_or_Viewer(BoardRole role)
    {
        var (owner, browser) = await app.SignInNewUserAsync();
        var user = await app.CreateUserAsync();
        var board = await browser.CreateBoardAsync();

        var response = await AddAsync(browser, board.Id, user.Email, role);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("A Member is added as an Editor or a Viewer.", await DetailAsync(response));
        Assert.Equal([owner.Id], (await MembersAsync(browser, board.Id)).Select(m => m.UserId));
    }

    [Theory]
    [InlineData("nobody@example.test")]
    [InlineData("not an email")]
    [InlineData("  ")]
    public async Task The_Owner_is_told_when_no_User_has_the_email(string email)
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var board = await owner.CreateBoardAsync();

        var response = await AddAsync(owner, board.Id, email);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("No User has that email.", await DetailAsync(response));
        Assert.Single(await MembersAsync(owner, board.Id));
    }

    [Fact]
    public async Task The_Owner_is_told_when_the_User_is_already_a_Member()
    {
        var (owner, browser) = await app.SignInNewUserAsync();
        var member = await app.CreateUserAsync();
        var board = await browser.CreateBoardAsync();
        (await AddAsync(browser, board.Id, member.Email)).EnsureSuccessStatusCode();

        foreach (var email in new[] { member.Email, owner.Email })
        {
            var response = await AddAsync(browser, board.Id, email);

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Equal("That User is already a Member.", await DetailAsync(response));
        }

        Assert.Equal(
            [BoardRole.Editor, BoardRole.Owner],
            (await MembersAsync(browser, board.Id)).Select(m => m.Role).Order());
    }

    [Fact]
    public async Task Adding_the_same_User_several_times_at_once_adds_them_once()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var user = await app.CreateUserAsync();
        var board = await owner.CreateBoardAsync();

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => AddAsync(owner, board.Id, user.Email)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.NoContent);
        Assert.Equal(7, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(2, (await MembersAsync(owner, board.Id)).Count);
    }

    [Theory]
    [InlineData(BoardRole.Editor)]
    [InlineData(BoardRole.Viewer)]
    public async Task A_Member_the_Owner_removes_can_no_longer_see_or_change_the_Board(BoardRole role)
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (member, browser) = await app.SignInNewUserAsync();
        var board = await owner.CreateBoardAsync();
        (await AddAsync(owner, board.Id, member.Email, role)).EnsureSuccessStatusCode();
        Assert.Single(await MembersAsync(owner, board.Id), m => m.UserId == member.Id);
        Assert.NotEmpty(await MembersAsync(browser, board.Id)); // They have the Board open.

        var response = await RemoveAsync(owner, board.Id, member.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync($"/api/boards/{board.Id}", cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await AddAsync(browser, board.Id, member.Email)).StatusCode);
        Assert.Empty((await browser.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);
        Assert.DoesNotContain(member.Id, (await MembersAsync(owner, board.Id)).Select(m => m.UserId));
    }

    [Fact]
    public async Task The_Owner_cannot_be_removed()
    {
        var (owner, browser) = await app.SignInNewUserAsync();
        var board = await browser.CreateBoardAsync();

        var response = await RemoveAsync(browser, board.Id, owner.Id);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("The Owner cannot be removed.", await DetailAsync(response));
        Assert.Equal([owner.Id], (await MembersAsync(browser, board.Id)).Select(m => m.UserId));
    }

    [Fact]
    public async Task Removing_a_User_who_is_not_a_Member_finds_nothing()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var stranger = await app.CreateUserAsync();
        var board = await owner.CreateBoardAsync();

        var response = await RemoveAsync(owner, board.Id, stranger.Id);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_Member_who_is_not_the_Owner_cannot_add_or_remove_Members()
    {
        var (owner, ownerBrowser) = await app.SignInNewUserAsync();
        var (member, memberBrowser) = await app.SignInNewUserAsync();
        var (other, _) = await app.SignInNewUserAsync();
        var stranger = await app.CreateUserAsync();
        var board = await ownerBrowser.CreateBoardAsync();
        (await AddAsync(ownerBrowser, board.Id, member.Email)).EnsureSuccessStatusCode();
        (await AddAsync(ownerBrowser, board.Id, other.Email)).EnsureSuccessStatusCode();

        HttpResponseMessage[] responses =
        [
            await AddAsync(memberBrowser, board.Id, stranger.Email),
            // Nor may they find out which emails are Users'.
            await AddAsync(memberBrowser, board.Id, "nobody@example.test"),
            await RemoveAsync(memberBrowser, board.Id, other.Id),
            await RemoveAsync(memberBrowser, board.Id, owner.Id),
            await RemoveAsync(memberBrowser, board.Id, member.Id),
        ];

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode));
        Assert.Equal(3, (await MembersAsync(ownerBrowser, board.Id)).Count);
    }

    [Fact]
    public async Task A_non_Member_cannot_add_or_remove_Members()
    {
        var (owner, ownerBrowser) = await app.SignInNewUserAsync();
        var (stranger, strangerBrowser) = await app.SignInNewUserAsync();
        var board = await ownerBrowser.CreateBoardAsync();

        var add = await AddAsync(strangerBrowser, board.Id, stranger.Email);
        var remove = await RemoveAsync(strangerBrowser, board.Id, owner.Id);

        Assert.Equal(HttpStatusCode.NotFound, add.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, remove.StatusCode);
        Assert.Equal([owner.Id], (await MembersAsync(ownerBrowser, board.Id)).Select(m => m.UserId));
    }

    [Fact]
    public async Task The_Owner_changes_a_Member_between_Editor_and_Viewer_which_holds_at_once()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (member, browser) = await app.SignInNewUserAsync();
        var board = (await owner.CreateBoardAsync()).Id;
        await app.AddMemberAsync(board, member);

        var demoted = await ChangeRoleAsync(owner, board, member.Id, BoardRole.Viewer);

        Assert.Equal(HttpStatusCode.NoContent, demoted.StatusCode);
        Assert.Equal(BoardRole.Viewer, await RoleAsync(browser, board, member.Id));
        var refused = await browser.PostAsJsonAsync($"/api/boards/{board}/lists", new AddListRequest("No"), cancel);
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);

        var promoted = await ChangeRoleAsync(owner, board, member.Id, BoardRole.Editor);

        Assert.Equal(HttpStatusCode.NoContent, promoted.StatusCode);
        Assert.Equal(BoardRole.Editor, await RoleAsync(browser, board, member.Id));
        await browser.AddListAsync(board, "Yes");
        Assert.Equal(["Yes"], (await browser.GetListsAsync(board)).Select(list => list.Name));
    }

    [Theory]
    [InlineData(BoardRole.Editor)]
    [InlineData(BoardRole.Viewer)]
    public async Task The_Owners_role_cannot_be_changed(BoardRole role)
    {
        var (owner, browser) = await app.SignInNewUserAsync();
        var board = (await browser.CreateBoardAsync()).Id;

        var response = await ChangeRoleAsync(browser, board, owner.Id, role);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("The Owner's role cannot be changed.", await DetailAsync(response));
        Assert.Equal(BoardRole.Owner, await RoleAsync(browser, board, owner.Id));
    }

    [Theory]
    [InlineData(BoardRole.Owner)]
    [InlineData((BoardRole)17)]
    public async Task Nobody_can_be_made_anything_but_Editor_or_Viewer(BoardRole role)
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var member = await app.CreateUserAsync();
        var board = (await owner.CreateBoardAsync()).Id;
        await app.AddMemberAsync(board, member);

        var response = await ChangeRoleAsync(owner, board, member.Id, role);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("A Member can be made an Editor or a Viewer only.", await DetailAsync(response));
        Assert.Equal(BoardRole.Editor, await RoleAsync(owner, board, member.Id));
    }

    [Fact]
    public async Task Only_the_Owner_changes_roles()
    {
        var (owner, ownerBrowser) = await app.SignInNewUserAsync();
        var (editor, editorBrowser) = await app.SignInNewUserAsync();
        var (viewer, viewerBrowser) = await app.SignInNewUserAsync();
        var (_, strangerBrowser) = await app.SignInNewUserAsync();
        var board = (await ownerBrowser.CreateBoardAsync()).Id;
        await app.AddMemberAsync(board, editor);
        await app.AddMemberAsync(board, viewer, BoardRole.Viewer);

        HttpResponseMessage[] refused =
        [
            await ChangeRoleAsync(editorBrowser, board, viewer.Id, BoardRole.Editor),
            await ChangeRoleAsync(editorBrowser, board, editor.Id, BoardRole.Viewer),
            await ChangeRoleAsync(editorBrowser, board, owner.Id, BoardRole.Viewer),
            await ChangeRoleAsync(viewerBrowser, board, viewer.Id, BoardRole.Editor),
            await ChangeRoleAsync(viewerBrowser, board, editor.Id, BoardRole.Viewer),
        ];
        var stranger = await ChangeRoleAsync(strangerBrowser, board, editor.Id, BoardRole.Viewer);

        Assert.All(refused, response => Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode));
        Assert.Equal(HttpStatusCode.NotFound, stranger.StatusCode);
        Assert.Equal(BoardRole.Editor, await RoleAsync(ownerBrowser, board, editor.Id));
        Assert.Equal(BoardRole.Viewer, await RoleAsync(ownerBrowser, board, viewer.Id));
    }

    [Fact]
    public async Task Changing_the_role_of_a_User_who_is_not_a_Member_finds_nothing_and_adds_nobody()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var stranger = await app.CreateUserAsync();
        var board = (await owner.CreateBoardAsync()).Id;

        var response = await ChangeRoleAsync(owner, board, stranger.Id, BoardRole.Viewer);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Single(await MembersAsync(owner, board));
    }

    private Task<HttpResponseMessage> ChangeRoleAsync(HttpClient browser, Guid boardId, Guid userId, BoardRole role) =>
        browser.PutAsJsonAsync($"/api/boards/{boardId}/members/{userId}", new ChangeRoleRequest(role), cancel);

    private async Task<BoardRole> RoleAsync(HttpClient browser, Guid boardId, Guid userId) =>
        (await MembersAsync(browser, boardId)).Single(m => m.UserId == userId).Role;

    private Task<HttpResponseMessage> AddAsync(
        HttpClient browser, Guid boardId, string email, BoardRole role = BoardRole.Editor) =>
        browser.PostAsJsonAsync($"/api/boards/{boardId}/members", new AddMemberRequest(email, role), cancel);

    private Task<HttpResponseMessage> RemoveAsync(HttpClient browser, Guid boardId, Guid userId) =>
        browser.DeleteAsync($"/api/boards/{boardId}/members/{userId}", cancel);

    private async Task<IReadOnlyList<MemberDto>> MembersAsync(HttpClient browser, Guid boardId) =>
        (await browser.GetFromJsonAsync<BoardDto>($"/api/boards/{boardId}", cancel))!.Members;

    private async Task<string?> DetailAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ProblemDetails>(cancel))!.Detail;
}
