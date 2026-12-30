using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

public sealed class MemberTests(PostgresServer postgres)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private async Task<(BoardApp App, HttpClient Alice, BoardDetail Board)> StartAsync()
    {
        var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        return (app, alice, await alice.RelaunchAsync());
    }

    private static Task<HttpResponseMessage> AddAsync(HttpClient client, Guid board, string email) =>
        client.PostAsJsonAsync($"/api/boards/{board}/members", new AddMemberRequest(email), Ct);

    private static Task<HttpResponseMessage> RemoveAsync(HttpClient client, Guid board, Guid user) =>
        client.DeleteAsync($"/api/boards/{board}/members/{user}", Ct);

    private static Guid Member(BoardDetail board, string name) => board.Members.Single(m => m.Name == name).UserId;

    [Fact]
    public async Task The_owner_adds_an_existing_user_by_email()
    {
        var (app, alice, board) = await StartAsync();
        await using var disposing = app;

        (await AddAsync(alice, board.Id, "  Carol@Example.test ")).EnsureSuccessStatusCode();

        var asCarol = await (await app.SignedInAsync(Clients.Carol)).RelaunchAsync();
        Assert.Equal(BoardRole.Member, asCarol.Role);
        Assert.Equal(["Alice Berg", "Bob Lind", "Carol Dahl"], asCarol.Members.Select(m => m.Name));
    }

    [Theory]
    [InlineData("nobody@example.test", HttpStatusCode.BadRequest, "No user has that email address.")]
    [InlineData("", HttpStatusCode.BadRequest, "No user has that email address.")]
    [InlineData(Clients.Bob, HttpStatusCode.Conflict, "already a member")]
    public async Task An_unknown_email_or_an_existing_member_gets_a_message(string email, HttpStatusCode status, string message)
    {
        var (app, alice, board) = await StartAsync();
        await using var disposing = app;

        var response = await AddAsync(alice, board.Id, email);

        Assert.Equal(status, response.StatusCode);
        Assert.Contains(message, await response.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task Only_the_owner_manages_members()
    {
        var (app, _, board) = await StartAsync();
        await using var disposing = app;
        var bob = await app.SignedInAsync(Clients.Bob);
        var carol = await app.SignedInAsync(Clients.Carol);

        Assert.Equal(HttpStatusCode.Forbidden, (await AddAsync(bob, board.Id, Clients.Carol)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await RemoveAsync(bob, board.Id, Member(board, "Alice Berg"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await AddAsync(carol, board.Id, Clients.Carol)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await RemoveAsync(carol, board.Id, Member(board, "Bob Lind"))).StatusCode);
        Assert.Equal(2, (await bob.RelaunchAsync()).Members.Length);
    }

    [Fact]
    public async Task Removing_a_member_unassigns_them_and_ends_their_access()
    {
        var (app, alice, board) = await StartAsync();
        await using var disposing = app;
        var bob = await app.SignedInAsync(Clients.Bob);
        var opened = await alice.CardAsync(board.Card("Move the blog to the new CMS").Id);
        var archived = board.Card("Accessibility audit");
        (await alice.PostAsJsonAsync($"/api/cards/{archived.Id}/archive", new CardVersionRequest(1), Ct)).EnsureSuccessStatusCode();

        (await RemoveAsync(alice, board.Id, Member(board, "Bob Lind"))).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync($"/api/boards/{board.Id}", Ct)).StatusCode);
        var after = await alice.RelaunchAsync();
        Assert.Equal([Member(board, "Alice Berg")], after.Members.Select(m => m.UserId));
        Assert.All(after.Lists.SelectMany(l => l.Cards), c => Assert.DoesNotContain(Member(board, "Bob Lind"), c.AssigneeIds));
        Assert.Equal(1, after.Card("Design the pricing page").Version); // Bob was not on it

        // A dialog opened before the removal must not overwrite it.
        Assert.Equal(HttpStatusCode.Conflict, (await alice.SaveAsync(opened.Id, opened.Unchanged())).StatusCode);
        (await alice.PostAsJsonAsync($"/api/cards/{archived.Id}/restore", new CardVersionRequest(3), Ct)).EnsureSuccessStatusCode();
        Assert.Empty((await alice.CardAsync(archived.Id)).AssigneeIds);
    }

    [Fact]
    public async Task The_owner_cannot_be_removed()
    {
        var (app, alice, board) = await StartAsync();
        await using var disposing = app;

        var response = await RemoveAsync(alice, board.Id, Member(board, "Alice Berg"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(2, (await alice.RelaunchAsync()).Members.Length);
        Assert.Equal(HttpStatusCode.NotFound, (await RemoveAsync(alice, board.Id, Guid.NewGuid())).StatusCode);
    }
}
