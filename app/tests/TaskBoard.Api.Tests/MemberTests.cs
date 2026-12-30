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

    [Fact]
    public async Task A_Member_the_Owner_removes_can_no_longer_see_or_change_the_Board()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (member, browser) = await app.SignInNewUserAsync();
        var board = await owner.CreateBoardAsync();
        (await AddAsync(owner, board.Id, member.Email)).EnsureSuccessStatusCode();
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

    private Task<HttpResponseMessage> AddAsync(HttpClient browser, Guid boardId, string email) =>
        browser.PostAsJsonAsync($"/api/boards/{boardId}/members", new AddMemberRequest(email, BoardRole.Editor), cancel);

    private Task<HttpResponseMessage> RemoveAsync(HttpClient browser, Guid boardId, Guid userId) =>
        browser.DeleteAsync($"/api/boards/{boardId}/members/{userId}", cancel);

    private async Task<IReadOnlyList<MemberDto>> MembersAsync(HttpClient browser, Guid boardId) =>
        (await browser.GetFromJsonAsync<BoardDto>($"/api/boards/{boardId}", cancel))!.Members;

    private async Task<string?> DetailAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ProblemDetails>(cancel))!.Detail;
}
