using System.Net;
using System.Net.Http.Json;
using TaskBoard.Data.Tests;
using TaskBoard.Shared;

namespace TaskBoard.Server.Tests;

public class MemberTests(PostgresFixture postgres) : ServerTest(postgres)
{
    private const string Blog = "Move the blog to the new CMS";

    [Fact]
    public async Task The_owner_adds_a_member_by_email_address()
    {
        var member = await ReadAsync<MemberInfo>(await AddAsync(" CAROL@example.test "));

        Assert.Equal(("Carol Dahl", BoardRole.Member), (member.DisplayName, member.Role));
        Assert.Equal(3, (await GetAsync<BoardDetails>(Carol, Url())).Members.Count);
    }

    [Fact]
    public async Task Only_someone_with_a_user_can_be_added()
    {
        var response = await AddAsync("dora@example.test");

        await AssertStatusAsync(HttpStatusCode.BadRequest, response);
        Assert.Contains("No user has this email address.", await response.Content.ReadAsStringAsync(Cancel));
    }

    [Theory]
    [InlineData("alice@example.test")]
    [InlineData("bob@example.test")]
    public async Task A_member_cannot_be_added_again(string email)
    {
        await AssertStatusAsync(HttpStatusCode.Conflict, await AddAsync(email));

        Assert.Equal([BoardRole.Owner, BoardRole.Member], (await BoardAsync()).Members.Select(m => m.Role));
    }

    [Fact]
    public async Task Of_two_additions_of_a_member_at_the_same_time_one_wins()
    {
        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => AddAsync("carol@example.test")));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(7, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Someone_who_is_not_a_member_cannot_be_removed()
    {
        var response = await Alice.DeleteAsync(Url($"members/{Guid.NewGuid()}"), Cancel);

        await AssertStatusAsync(HttpStatusCode.NotFound, response);
    }

    [Fact]
    public async Task The_owner_stays()
    {
        var aliceId = await UserIdAsync("Alice Berg");

        await AssertStatusAsync(HttpStatusCode.Conflict, await Alice.DeleteAsync(Url($"members/{aliceId}"), Cancel));
    }

    [Fact]
    public async Task A_removed_member_loses_access_and_their_assignments_are_hidden_until_they_are_back()
    {
        var bobId = await UserIdAsync("Bob Lind");

        await AssertStatusAsync(HttpStatusCode.NoContent, await Alice.DeleteAsync(Url($"members/{bobId}"), Cancel));

        await AssertStatusAsync(HttpStatusCode.NotFound, await Bob.GetAsync(Url(), Cancel));
        Assert.Empty(await GetAsync<List<BoardSummary>>(Bob, "/api/boards"));
        Assert.DoesNotContain(bobId, (await SummaryAsync(Blog)).AssigneeIds);
        Assert.DoesNotContain(bobId, (await CardAsync(Blog)).AssigneeIds);

        await ReadAsync<MemberInfo>(await AddAsync("bob@example.test"));

        Assert.Contains(bobId, (await SummaryAsync(Blog)).AssigneeIds);
        await GetAsync<BoardDetails>(Bob, Url());
    }

    [Fact]
    public async Task Saving_a_card_keeps_the_assignment_of_a_removed_member()
    {
        var bobId = await UserIdAsync("Bob Lind");
        var opened = await CardAsync(Blog);
        await Alice.DeleteAsync(Url($"members/{bobId}"), Cancel);

        // The dialog was opened before the removal, so its request still names Bob.
        await ReadAsync<CardDetails>(await SaveAsync(Alice, opened.Id, Unchanged(opened) with { Title = "Blog" }));
        var reopened = await CardAsync(opened.Id);
        await ReadAsync<CardDetails>(await SaveAsync(Alice, opened.Id, Unchanged(reopened) with { AssigneeIds = [] }));

        await AddAsync("bob@example.test");
        Assert.Equal([bobId], (await CardAsync(opened.Id)).AssigneeIds);
    }

    [Fact]
    public async Task A_dialog_opened_before_a_member_came_back_cannot_save_over_their_assignments()
    {
        var bobId = await UserIdAsync("Bob Lind");
        await Alice.DeleteAsync(Url($"members/{bobId}"), Cancel);
        var opened = await CardAsync(Blog);

        await AddAsync("bob@example.test");
        var response = await SaveAsync(Alice, opened.Id, Unchanged(opened));

        await AssertStatusAsync(HttpStatusCode.Conflict, response);
        Assert.Contains(bobId, (await CardAsync(opened.Id)).AssigneeIds);
    }

    private Task<HttpResponseMessage> AddAsync(string email) =>
        Alice.PostAsJsonAsync(Url("members"), new AddMemberRequest(email), Cancel);
}
