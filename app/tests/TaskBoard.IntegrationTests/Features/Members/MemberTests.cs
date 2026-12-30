using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts.Boards;
using TaskBoard.Contracts.Members;
using TaskBoard.IntegrationTests.Infrastructure;
using TaskBoard.Rules.Boards;

namespace TaskBoard.IntegrationTests.Features.Members;

public class MemberTests(TaskBoardApp app)
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_owner_adds_a_user_as_a_member_by_email_address()
    {
        var alice = await app.SignInAsync(TaskBoardApp.Alice);
        var carol = await app.SignInAsync(TaskBoardApp.Carol);
        var board = await CreateBoardAsync(alice);

        var response = await AddAsync(alice, board, "  Carol@Example.test ");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var seen = await carol.GetFromJsonAsync<BoardDetail>($"/api/boards/{board}", Cancel);
        Assert.Equal(BoardRole.Member, seen!.Role);
        Assert.Equal(["Alice Berg", "Carol Dahl"], seen.Members.Select(member => member.Name));
    }

    [Theory]
    [InlineData("nobody@example.test", HttpStatusCode.BadRequest, "No user has the email address nobody@example.test.")]
    [InlineData("", HttpStatusCode.BadRequest, "Enter an email address.")]
    [InlineData(null, HttpStatusCode.BadRequest, "Enter an email address.")]
    [InlineData(TaskBoardApp.Alice, HttpStatusCode.Conflict, "Alice Berg is already a member of this board.")]
    public async Task Adding_says_why_it_was_refused_and_changes_nothing(string? email, HttpStatusCode status, string message)
    {
        var alice = await app.SignInAsync(TaskBoardApp.Alice);
        var board = await CreateBoardAsync(alice);

        var response = await AddAsync(alice, board, email!);

        Assert.Equal(status, response.StatusCode);
        Assert.Contains(message, await response.Content.ReadAsStringAsync(Cancel));
        var member = Assert.Single((await alice.GetFromJsonAsync<BoardDetail>($"/api/boards/{board}", Cancel))!.Members);
        Assert.Equal(BoardRole.Owner, member.Role);
    }

    [Fact]
    public async Task Adding_the_same_user_several_times_at_once_adds_them_once_and_refuses_the_rest()
    {
        var alice = await app.SignInAsync(TaskBoardApp.Alice);
        // One round can pass by luck of timing.
        for (var round = 0; round < 10; round++)
        {
            var board = await CreateBoardAsync(alice);

            var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => AddAsync(alice, board, TaskBoardApp.Bob)));

            Assert.Equal(
                [HttpStatusCode.NoContent, .. Enumerable.Repeat(HttpStatusCode.Conflict, 7)],
                responses.Select(response => response.StatusCode).Order());
        }
    }

    [Fact]
    public async Task A_removed_member_can_no_longer_see_the_board()
    {
        var alice = await app.SignInAsync(TaskBoardApp.Alice);
        var bob = await app.SignInAsync(TaskBoardApp.Bob);
        var board = await CreateBoardAsync(alice);
        (await AddAsync(alice, board, TaskBoardApp.Bob)).EnsureSuccessStatusCode();

        var response = await alice.DeleteAsync($"/api/boards/{board}/members/{await UserIdAsync(alice, board, "Bob Lind")}", Cancel);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync($"/api/boards/{board}", Cancel)).StatusCode);
        Assert.DoesNotContain((await bob.GetFromJsonAsync<List<BoardSummary>>("/api/boards", Cancel))!, summary => summary.Id == board);
    }

    [Fact]
    public async Task The_owner_cannot_be_removed()
    {
        var alice = await app.SignInAsync(TaskBoardApp.Alice);
        var board = await CreateBoardAsync(alice);

        var response = await alice.DeleteAsync($"/api/boards/{board}/members/{await UserIdAsync(alice, board, "Alice Berg")}", Cancel);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(BoardRole.Owner, (await alice.GetFromJsonAsync<BoardDetail>($"/api/boards/{board}", Cancel))!.Role);
    }

    [Fact]
    public async Task Removing_someone_who_is_not_a_member_is_not_found()
    {
        var alice = await app.SignInAsync(TaskBoardApp.Alice);
        var board = await CreateBoardAsync(alice);

        var response = await alice.DeleteAsync($"/api/boards/{board}/members/{Guid.NewGuid()}", Cancel);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData(TaskBoardApp.Bob, HttpStatusCode.Forbidden)]
    [InlineData(TaskBoardApp.Carol, HttpStatusCode.NotFound)]
    public async Task Only_the_owner_can_add_and_remove_members(string email, HttpStatusCode refusal)
    {
        var alice = await app.SignInAsync(TaskBoardApp.Alice);
        var other = await app.SignInAsync(email);
        var board = await CreateBoardAsync(alice);
        (await AddAsync(alice, board, TaskBoardApp.Bob)).EnsureSuccessStatusCode();
        var alicesId = await UserIdAsync(alice, board, "Alice Berg");
        var bobsId = await UserIdAsync(alice, board, "Bob Lind");

        Assert.Equal(refusal, (await AddAsync(other, board, TaskBoardApp.Carol)).StatusCode);
        Assert.Equal(refusal, (await other.DeleteAsync($"/api/boards/{board}/members/{bobsId}", Cancel)).StatusCode);
        Assert.Equal(refusal, (await other.DeleteAsync($"/api/boards/{board}/members/{alicesId}", Cancel)).StatusCode);
        var after = await alice.GetFromJsonAsync<BoardDetail>($"/api/boards/{board}", Cancel);
        Assert.Equal(["Alice Berg", "Bob Lind"], after!.Members.Select(member => member.Name));
    }

    private static async Task<Guid> UserIdAsync(HttpClient client, Guid board, string name) =>
        (await client.GetFromJsonAsync<BoardDetail>($"/api/boards/{board}", Cancel))!.Members.Single(member => member.Name == name).UserId;

    private static Task<HttpResponseMessage> AddAsync(HttpClient client, Guid board, string email) =>
        client.PostAsJsonAsync($"/api/boards/{board}/members", new AddMemberRequest(email), Cancel);

    private static async Task<Guid> CreateBoardAsync(HttpClient owner)
    {
        var response = await owner.PostAsJsonAsync("/api/boards", new CreateBoardRequest($"Members {Guid.NewGuid():N}"), Cancel);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<BoardSummary>(Cancel))!.Id;
    }
}
