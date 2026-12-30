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

    private static Task<HttpResponseMessage> AddAsync(HttpClient client, Guid board, string email, BoardRole role = BoardRole.Editor) =>
        client.PostAsJsonAsync($"/api/boards/{board}/members", new AddMemberRequest(email, role), Ct);

    private static Task<HttpResponseMessage> ChangeAsync(HttpClient client, Guid board, Guid user, BoardRole role) =>
        client.PutAsJsonAsync($"/api/boards/{board}/members/{user}", new ChangeRoleRequest(role), Ct);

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
        Assert.Equal(BoardRole.Editor, asCarol.Role);
        Assert.Equal(["Alice Berg", "Bob Lind", "Carol Dahl", "Dave Holm"], asCarol.Members.Select(m => m.Name));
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
        Assert.Equal(3, (await bob.RelaunchAsync()).Members.Length);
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
        Assert.Equal([Member(board, "Alice Berg"), Member(board, "Dave Holm")], after.Members.Select(m => m.UserId));
        Assert.All(after.Lists.SelectMany(l => l.Cards), c => Assert.DoesNotContain(Member(board, "Bob Lind"), c.AssigneeIds));
        Assert.Equal(1, after.Card("Design the pricing page").Version); // Bob was not on it

        // A dialog opened before the removal must not overwrite it.
        Assert.Equal(HttpStatusCode.Conflict, (await alice.SaveAsync(opened.Id, opened.Unchanged())).StatusCode);
        (await alice.PostAsJsonAsync($"/api/cards/{archived.Id}/restore", new CardVersionRequest(3), Ct)).EnsureSuccessStatusCode();
        Assert.Empty((await alice.CardAsync(archived.Id)).AssigneeIds);
    }

    [Theory]
    [InlineData(BoardRole.Editor)]
    [InlineData(BoardRole.Viewer)]
    public async Task The_owner_chooses_the_role_of_someone_added(BoardRole role)
    {
        var (app, alice, board) = await StartAsync();
        await using var disposing = app;

        (await AddAsync(alice, board.Id, Clients.Carol, role)).EnsureSuccessStatusCode();

        Assert.Equal(role, (await (await app.SignedInAsync(Clients.Carol)).RelaunchAsync()).Role);
    }

    // Numbers too: the JSON reader accepts them in place of names.
    [Theory]
    [InlineData("{}")]
    [InlineData("""{"role":null}""")]
    [InlineData("""{"role":"Owner"}""")]
    [InlineData("""{"role":0}""")]
    [InlineData("""{"role":7}""")]
    public async Task Nobody_is_added_or_changed_without_being_made_editor_or_viewer(string json)
    {
        var (app, alice, board) = await StartAsync();
        await using var disposing = app;
        var bob = Member(board, "Bob Lind");

        var added = await alice.PostAsync($"/api/boards/{board.Id}/members",
            Json(json.Replace("{", """{"email":"carol@example.test",""").Replace(",}", "}")), Ct);
        var changed = await alice.PutAsync($"/api/boards/{board.Id}/members/{bob}", Json(json), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, added.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, changed.StatusCode);
        Assert.Equivalent(board.Members, (await alice.RelaunchAsync()).Members, strict: true);
    }

    private static StringContent Json(string json) => new(json, System.Text.Encoding.UTF8, "application/json");

    [Fact]
    public async Task The_owner_changes_a_role_and_it_applies_at_once_without_touching_cards()
    {
        var (app, alice, board) = await StartAsync();
        await using var disposing = app;
        var bob = await app.SignedInAsync(Clients.Bob);
        var list = board.List("Review");
        var id = Member(board, "Bob Lind");

        (await ChangeAsync(alice, board.Id, id, BoardRole.Viewer)).EnsureSuccessStatusCode();

        var refused = await bob.PostAsJsonAsync($"/api/lists/{list.Id}/cards", new AddCardRequest("x"), Ct);
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        var after = await alice.RelaunchAsync();
        Assert.Equal(BoardRole.Viewer, after.Members.Single(m => m.UserId == id).Role);
        Assert.Equivalent(board.Lists, after.Lists, strict: true); // still assigned, same versions

        (await ChangeAsync(alice, board.Id, id, BoardRole.Editor)).EnsureSuccessStatusCode();

        (await bob.PostAsJsonAsync($"/api/lists/{list.Id}/cards", new AddCardRequest("x"), Ct)).EnsureSuccessStatusCode();
    }

    [Theory]
    [InlineData(BoardRole.Editor)]
    [InlineData(BoardRole.Viewer)]
    public async Task Only_the_owner_changes_roles_and_never_the_owners(BoardRole bobs)
    {
        var (app, alice, board) = await StartAsync();
        await using var disposing = app;
        (await ChangeAsync(alice, board.Id, Member(board, "Bob Lind"), bobs)).EnsureSuccessStatusCode();
        var bob = await app.SignedInAsync(Clients.Bob);

        Assert.Equal(HttpStatusCode.Forbidden, (await ChangeAsync(bob, board.Id, Member(board, "Bob Lind"), BoardRole.Editor)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await AddAsync(bob, board.Id, Clients.Carol)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await ChangeAsync(alice, board.Id, Member(board, "Alice Berg"), BoardRole.Editor)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await ChangeAsync(alice, board.Id, Guid.NewGuid(), BoardRole.Viewer)).StatusCode);
        Assert.Equal(["Alice Berg:Owner", $"Bob Lind:{bobs}", "Dave Holm:Viewer"],
            (await alice.RelaunchAsync()).Members.Select(m => $"{m.Name}:{m.Role}"));
    }

    [Fact]
    public async Task The_owner_cannot_be_removed()
    {
        var (app, alice, board) = await StartAsync();
        await using var disposing = app;

        var response = await RemoveAsync(alice, board.Id, Member(board, "Alice Berg"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(3, (await alice.RelaunchAsync()).Members.Length);
        Assert.Equal(HttpStatusCode.NotFound, (await RemoveAsync(alice, board.Id, Guid.NewGuid())).StatusCode);
    }
}
