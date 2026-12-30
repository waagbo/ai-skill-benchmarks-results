using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared.Boards;
using TaskBoard.Shared.Cards;
using TaskBoard.Shared.Lists;
using TaskBoard.Shared.Members;
using static TaskBoard.Api.Tests.TestCards;

namespace TaskBoard.Api.Tests;

public class OwnerTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    /// <summary>A Board of Alice's own for one test.</summary>
    private static async Task<string> NewBoard(HttpClient owner, string name)
    {
        var response = await owner.PostAsJsonAsync("/api/boards", new CreateBoardRequest(name));
        return response.Headers.Location!.ToString();
    }

    private static async Task<BoardDetails> Get(HttpClient client, string board) =>
        (await client.GetFromJsonAsync<BoardDetails>(board))!;

    private static Task<HttpResponseMessage> Add(HttpClient client, string board, string email) =>
        client.PostAsJsonAsync($"{board}/members", new AddMemberRequest(email));

    [Fact]
    public async Task The_Owner_adds_an_existing_User_by_email_and_they_can_open_the_Board()
    {
        var alice = await app.SignInAsync();
        var carol = await app.SignInAsync(TaskBoardApp.Carol);
        var board = await NewBoard(alice, "Adding");

        var response = await Add(alice, board, "  Carol@Example.test ");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["Alice Berg", "Carol Dahl"], (await Get(carol, board)).Members.Select(m => m.Name));
        // Adding someone who is already there changes nothing.
        Assert.Equal(HttpStatusCode.NoContent, (await Add(alice, board, TaskBoardApp.Carol)).StatusCode);
        Assert.Equal(2, (await Get(alice, board)).Members.Count);
    }

    [Theory]
    [InlineData("nobody@example.test", "No user has that email address.")]
    [InlineData("   ", "Enter an email address.")]
    public async Task The_Owner_is_told_when_no_User_has_the_email(string email, string message)
    {
        var alice = await app.SignInAsync();
        var board = await NewBoard(alice, "Unknown email");

        var response = await Add(alice, board, email);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(message, await response.Content.ReadAsStringAsync());
        Assert.Single((await Get(alice, board)).Members);
    }

    /// <summary>A Board of Alice's with Bob on it.</summary>
    private static async Task<(string Url, BoardDetails Board, Guid Alice, Guid Bob)> BoardWithBob(HttpClient alice, string name)
    {
        var url = await NewBoard(alice, name);
        await Add(alice, url, TaskBoardApp.Bob);
        await alice.PostAsJsonAsync($"{url}/lists", new ListNameRequest("To do"));
        var board = await Get(alice, url);
        return (url, board, board.Members.Single(m => m.IsOwner).UserId, board.Members.Single(m => !m.IsOwner).UserId);
    }

    private static async Task<string> NewCard(HttpClient client, string board, Guid listId, string title, params Guid[] assignees)
    {
        var response = await client.PostAsJsonAsync($"{board}/lists/{listId}/cards", new AddCardRequest(title));
        var card = response.Headers.Location!.ToString();
        var saved = await client.PutAsJsonAsync(card, await Open(client, card) with { AssigneeIds = [.. assignees] });
        saved.EnsureSuccessStatusCode();
        return card;
    }

    private static Task<HttpResponseMessage> Remove(HttpClient client, string board, Guid userId) =>
        client.DeleteAsync($"{board}/members/{userId}");

    [Fact]
    public async Task A_removed_Member_loses_access()
    {
        var alice = await app.SignInAsync();
        var bob = await app.SignInAsync(TaskBoardApp.Bob);
        var (url, _, _, bobId) = await BoardWithBob(alice, "Access ends");

        var response = await Remove(alice, url, bobId);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync(url)).StatusCode);
        Assert.DoesNotContain("Access ends", (await bob.GetFromJsonAsync<BoardSummary[]>("/api/boards"))!.Select(b => b.Name));
        Assert.Equal(["Alice Berg"], (await Get(alice, url)).Members.Select(m => m.Name));
        Assert.Equal(HttpStatusCode.NotFound, (await Remove(alice, url, bobId)).StatusCode);
    }

    [Fact]
    public async Task A_removed_Member_is_unassigned_which_changes_the_version_of_those_Cards_only()
    {
        var alice = await app.SignInAsync();
        var (url, board, aliceId, bobId) = await BoardWithBob(alice, "Unassigned");
        var list = board.Lists[0].Id;
        var shared = await NewCard(alice, url, list, "Shared", aliceId, bobId);
        var untouched = await NewCard(alice, url, list, "Untouched", aliceId);
        var archived = await NewCard(alice, url, list, "Archived", bobId);
        (await alice.PostAsync($"{archived}/archive", null)).EnsureSuccessStatusCode();
        var sharedBefore = await Open(alice, shared);
        var untouchedBefore = await Open(alice, untouched);
        // Bob is also on the seeded Board, which this must not touch.
        var seeded = (await alice.GetFromJsonAsync<BoardSummary[]>("/api/boards"))!.Single(b => b.Name == "Website relaunch");
        var seededBefore = await Get(alice, $"/api/boards/{seeded.Id}");

        (await Remove(alice, url, bobId)).EnsureSuccessStatusCode();

        var sharedNow = await Open(alice, shared);
        Assert.Equal([aliceId], sharedNow.AssigneeIds);
        Assert.NotEqual(sharedBefore.Version, sharedNow.Version);
        Assert.Equal(HttpStatusCode.Conflict, (await alice.PutAsJsonAsync(shared, sharedBefore with { Title = "Stale" })).StatusCode);
        Assert.Equal(untouchedBefore.Version, (await Open(alice, untouched)).Version);
        (await alice.PostAsync($"{archived}/restore", null)).EnsureSuccessStatusCode();
        Assert.Empty((await Open(alice, archived)).AssigneeIds);
        Assert.Equal(
            seededBefore.Lists.SelectMany(l => l.Cards).SelectMany(c => c.AssigneeIds),
            (await Get(alice, $"/api/boards/{seeded.Id}")).Lists.SelectMany(l => l.Cards).SelectMany(c => c.AssigneeIds));
    }

    [Fact]
    public async Task The_Owner_cannot_be_removed()
    {
        var alice = await app.SignInAsync();
        var (url, _, aliceId, _) = await BoardWithBob(alice, "Owner stays");

        var response = await Remove(alice, url, aliceId);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(2, (await Get(alice, url)).Members.Count);
    }

    [Fact]
    public async Task A_deleted_Board_is_hidden_from_everyone()
    {
        var alice = await app.SignInAsync();
        var bob = await app.SignInAsync(TaskBoardApp.Bob);
        var (url, board, aliceId, _) = await BoardWithBob(alice, "Doomed");
        var card = await NewCard(alice, url, board.Lists[0].Id, "Buried", aliceId);

        var response = await alice.DeleteAsync(url);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        foreach (var client in new[] { alice, bob })
        {
            Assert.DoesNotContain("Doomed", (await client.GetFromJsonAsync<BoardSummary[]>("/api/boards"))!.Select(b => b.Name));
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(url)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(card)).StatusCode);
        }
    }

    [Theory]
    [InlineData("POST", "/members")]
    [InlineData("DELETE", "/members/{alice}")]
    [InlineData("DELETE", "/members/{bob}")]
    [InlineData("DELETE", "")]
    public async Task Only_the_Owner_manages_Members_and_deletes_the_Board(string method, string path)
    {
        var alice = await app.SignInAsync();
        var bob = await app.SignInAsync(TaskBoardApp.Bob);
        var carol = await app.SignInAsync(TaskBoardApp.Carol);
        var (url, _, aliceId, bobId) = await BoardWithBob(alice, $"Reserved {method} {path}");
        HttpRequestMessage Request() => new(new HttpMethod(method), url + path.Replace("{alice}", $"{aliceId}").Replace("{bob}", $"{bobId}"))
        {
            Content = method == "POST" ? JsonContent.Create(new AddMemberRequest(TaskBoardApp.Carol)) : null,
        };

        // Bob is a Member; Carol is not, and is told no more than that there is no such Board.
        Assert.Equal(HttpStatusCode.Forbidden, (await bob.SendAsync(Request())).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await carol.SendAsync(Request())).StatusCode);
        Assert.Equal(["Alice Berg", "Bob Lind"], (await Get(alice, url)).Members.Select(m => m.Name));
    }
}

public class DeletedBoardRestartTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    [Fact]
    public async Task A_database_with_a_deleted_Board_is_not_seeded_again()
    {
        var alice = await app.SignInAsync();
        var board = Assert.Single((await alice.GetFromJsonAsync<BoardSummary[]>("/api/boards"))!);
        (await alice.DeleteAsync($"/api/boards/{board.Id}")).EnsureSuccessStatusCode();

        await using var restarted = app.Restart();
        var again = await restarted.SignInAsync();

        Assert.Empty((await again.GetFromJsonAsync<BoardSummary[]>("/api/boards"))!);
    }
}
