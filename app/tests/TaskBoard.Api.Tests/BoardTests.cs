using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Api.Tests.Infrastructure;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Api.Tests;

public sealed class BoardTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private readonly CancellationToken cancel = TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_new_Board_is_listed_for_its_creator_who_is_its_Owner()
    {
        var (user, browser) = await app.SignInNewUserAsync("Dana Ek");

        var response = await browser.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Roadmap"), cancel);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var tile = Assert.Single((await browser.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);
        Assert.Equal("Roadmap", tile.Name);
        var board = (await browser.GetFromJsonAsync<BoardDto>($"/api/boards/{tile.Id}", cancel))!;
        Assert.Equal(("Roadmap", BoardRole.Owner), (board.Name, board.Role));
        Assert.Equal([new MemberDto(user.Id, user.Email, "Dana Ek", BoardRole.Owner)], board.Members);
    }

    [Fact]
    public async Task The_overview_holds_the_Boards_the_User_is_a_Member_of_ordered_by_name()
    {
        var (user, browser) = await app.SignInNewUserAsync();
        var (_, other) = await app.SignInNewUserAsync();
        await browser.CreateBoardAsync("Website");
        await browser.CreateBoardAsync("apps");
        var shared = await other.CreateBoardAsync("Marketing");
        await app.AddMemberAsync(shared.Id, user);
        await other.CreateBoardAsync("Not theirs");

        var tiles = await browser.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel);

        Assert.Equal(["apps", "Marketing", "Website"], tiles!.Select(tile => tile.Name));
    }

    [Fact]
    public async Task A_User_with_no_Boards_has_an_empty_overview()
    {
        var (_, browser) = await app.SignInNewUserAsync();

        Assert.Empty((await browser.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task A_Board_without_a_name_is_refused(string? name)
    {
        var (_, browser) = await app.SignInNewUserAsync();

        var response = await browser.PostAsJsonAsync("/api/boards", new { name }, cancel);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty((await browser.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);
    }

    [Fact]
    public async Task A_name_longer_than_200_characters_is_refused()
    {
        var (_, browser) = await app.SignInNewUserAsync();

        var tooLong = await browser.PostAsJsonAsync("/api/boards", new CreateBoardRequest(new string('a', 201)), cancel);
        var longest = await browser.PostAsJsonAsync("/api/boards", new CreateBoardRequest(new string('a', 200)), cancel);

        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        Assert.Equal(HttpStatusCode.Created, longest.StatusCode);
    }

    [Fact]
    public async Task Spaces_around_a_name_are_not_part_of_it()
    {
        var (_, browser) = await app.SignInNewUserAsync();

        var board = await browser.CreateBoardAsync("  Roadmap ");

        Assert.Equal("Roadmap", board.Name);
    }

    [Fact]
    public async Task A_Member_opens_the_Board_and_sees_who_its_Members_are()
    {
        var (owner, ownerBrowser) = await app.SignInNewUserAsync("Zoe Zed");
        var (member, memberBrowser) = await app.SignInNewUserAsync("Adam Ahl");
        var created = await ownerBrowser.CreateBoardAsync("Shared");
        await app.AddMemberAsync(created.Id, member);

        var board = (await memberBrowser.GetFromJsonAsync<BoardDto>($"/api/boards/{created.Id}", cancel))!;

        Assert.Equal(("Shared", BoardRole.Member), (board.Name, board.Role));
        Assert.Equal(
            [("Adam Ahl", BoardRole.Member), ("Zoe Zed", BoardRole.Owner)],
            board.Members.Select(m => (m.Name, m.Role)));
    }

    [Fact]
    public async Task A_non_Member_gets_the_same_answer_as_for_a_Board_that_does_not_exist()
    {
        var (_, ownerBrowser) = await app.SignInNewUserAsync();
        var (_, stranger) = await app.SignInNewUserAsync();
        var board = await ownerBrowser.CreateBoardAsync();

        foreach (var method in new[] { HttpMethod.Get, HttpMethod.Delete })
        {
            var theirs = await Answer(stranger, method, board.Id);
            var missing = await Answer(stranger, method, Guid.NewGuid());

            Assert.Equal(HttpStatusCode.NotFound, theirs.Status);
            Assert.Equal(missing, theirs);
        }

        Assert.Equal(HttpStatusCode.OK, (await Answer(ownerBrowser, HttpMethod.Get, board.Id)).Status);
    }

    [Fact]
    public async Task A_Board_the_Owner_deletes_is_gone_for_every_Member()
    {
        var (_, ownerBrowser) = await app.SignInNewUserAsync();
        var (member, memberBrowser) = await app.SignInNewUserAsync();
        var board = await ownerBrowser.CreateBoardAsync("Finished");
        var kept = await ownerBrowser.CreateBoardAsync("Kept");
        await app.AddMemberAsync(board.Id, member);

        var response = await ownerBrowser.DeleteAsync($"/api/boards/{board.Id}", cancel);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal([kept], (await ownerBrowser.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);
        Assert.Empty((await memberBrowser.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);
        foreach (var browser in new[] { ownerBrowser, memberBrowser })
        {
            foreach (var method in new[] { HttpMethod.Get, HttpMethod.Delete })
            {
                var deleted = await Answer(browser, method, board.Id);
                Assert.Equal(await Answer(browser, method, Guid.NewGuid()), deleted);
                Assert.Equal(HttpStatusCode.NotFound, deleted.Status);
            }
        }
    }

    [Fact]
    public async Task A_Member_who_is_not_the_Owner_cannot_delete_the_Board()
    {
        var (_, ownerBrowser) = await app.SignInNewUserAsync();
        var (member, memberBrowser) = await app.SignInNewUserAsync();
        var board = await ownerBrowser.CreateBoardAsync();
        await app.AddMemberAsync(board.Id, member);

        var response = await memberBrowser.DeleteAsync($"/api/boards/{board.Id}", cancel);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Answer(ownerBrowser, HttpMethod.Get, board.Id)).Status);
    }

    /// <summary>The API cannot show this: it offers no way to see or restore a Deleted board (ADR-0001).</summary>
    [Fact]
    public async Task A_Deleted_board_is_still_stored_with_its_Members()
    {
        var (owner, browser) = await app.SignInNewUserAsync();
        var board = await browser.CreateBoardAsync("Old plans");

        (await browser.DeleteAsync($"/api/boards/{board.Id}", cancel)).EnsureSuccessStatusCode();

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var stored = await db.Boards.Include(b => b.Members).SingleAsync(b => b.Id == board.Id, cancel);
        Assert.Equal("Old plans", stored.Name);
        Assert.Equal([owner.Id], stored.Members.Select(m => m.UserId));
    }

    private async Task<(HttpStatusCode Status, string Body)> Answer(HttpClient browser, HttpMethod method, Guid boardId)
    {
        var response = await browser.SendAsync(new HttpRequestMessage(method, $"/api/boards/{boardId}"), cancel);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(cancel));
    }
}
