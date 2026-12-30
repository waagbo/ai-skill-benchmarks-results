using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public class MemberTests(PostgresServer postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AppFactory NewApp() => new(postgres.NewDatabase());

    private static async Task<(HttpClient Alice, BoardDto Board)> OwnerAsync(AppFactory app)
    {
        var alice = await app.SignInAsync("alice@example.test");
        return (alice, await alice.SeededBoardAsync());
    }

    private static Task<HttpResponseMessage> AddAsync(HttpClient client, Guid boardId, string email) =>
        client.PostAsJsonAsync($"/api/boards/{boardId}/members", new AddMemberRequest(email), Ct);

    private static Task<HttpResponseMessage> RemoveAsync(HttpClient client, Guid boardId, Guid userId) =>
        client.DeleteAsync($"/api/boards/{boardId}/members/{userId}", Ct);

    private static Guid Member(BoardDto board, string name) => board.Members.Single(m => m.DisplayName == name).UserId;

    [Fact]
    public async Task The_owner_adds_an_existing_user_by_email_who_can_then_see_the_board()
    {
        await using var app = NewApp();
        var (alice, board) = await OwnerAsync(app);
        var carol = await app.SignInAsync("carol@example.test");

        var response = await AddAsync(alice, board.Id, "  Carol@Example.test ");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var view = await carol.BoardAsync(board.Id);
        Assert.Equal(["Alice Berg True", "Bob Lind False", "Carol Dahl False"],
            view.Members.Select(m => $"{m.DisplayName} {m.IsOwner}"));
        Assert.False(view.IsOwner);
    }

    [Theory]
    [InlineData("nobody@example.test", HttpStatusCode.BadRequest, MemberMessages.UnknownEmail)]
    [InlineData("", HttpStatusCode.BadRequest, MemberMessages.UnknownEmail)]
    [InlineData("bob@example.test", HttpStatusCode.Conflict, MemberMessages.AlreadyMember)]
    [InlineData("alice@example.test", HttpStatusCode.Conflict, MemberMessages.AlreadyMember)]
    public async Task An_unknown_address_or_an_existing_member_gets_a_clear_message(
        string email, HttpStatusCode status, string message)
    {
        await using var app = NewApp();
        var (alice, board) = await OwnerAsync(app);

        var response = await AddAsync(alice, board.Id, email);

        Assert.Equal(status, response.StatusCode);
        Assert.Contains(message, await response.Content.ReadAsStringAsync(Ct));
        Assert.Equal(2, (await alice.BoardAsync(board.Id)).Members.Length);
    }

    [Theory]
    [InlineData("bob@example.test", HttpStatusCode.Forbidden)] // a member, not the owner
    [InlineData("carol@example.test", HttpStatusCode.NotFound)] // not on the board
    public async Task Only_the_owner_adds_or_removes_members(string email, HttpStatusCode expected)
    {
        await using var app = NewApp();
        var (alice, board) = await OwnerAsync(app);
        var client = await app.SignInAsync(email);

        var add = await AddAsync(client, board.Id, "carol@example.test");
        var removeBob = await RemoveAsync(client, board.Id, Member(board, "Bob Lind"));
        var removeOwner = await RemoveAsync(client, board.Id, Member(board, "Alice Berg"));

        Assert.All([add, removeBob, removeOwner], r => Assert.Equal(expected, r.StatusCode));
        Assert.Equal(2, (await alice.BoardAsync(board.Id)).Members.Length);
    }

    [Fact]
    public async Task Removing_a_member_ends_their_access_and_unassigns_them_everywhere_on_the_board()
    {
        await using var app = NewApp();
        var (alice, board) = await OwnerAsync(app);
        var bob = await app.SignInAsync("bob@example.test");
        var bobId = Member(board, "Bob Lind");
        var archived = board.Card("Set up the staging environment");
        await app.ArchiveDirectlyAsync(archived.Id);

        var response = await RemoveAsync(alice, board.Id, bobId);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync($"/api/boards/{board.Id}", Ct)).StatusCode);
        var cards = await app.QueryAsync(db => db.Cards.Include(c => c.Assignees).ToListAsync(Ct));
        Assert.DoesNotContain(cards.SelectMany(c => c.Assignees), a => a.UserId == bobId);
        // Losing an assignee is a change to a card, so someone with it open is told; other cards are not touched.
        Assert.Equal(
            [
                "Accessibility audit", "Choose an analytics tool", "Move the blog to the new CMS",
                "Set up the staging environment",
            ],
            cards.Where(c => c.Version == 2).Select(c => c.Title).Order());
        Assert.Equal(4, cards.Count(c => c.Version == 1));
        var blog = (await alice.BoardAsync(board.Id)).Card("Move the blog to the new CMS");
        Assert.Equal([Member(board, "Alice Berg")], blog.AssigneeIds);
    }

    [Fact]
    public async Task Someone_added_again_is_not_assigned_to_anything()
    {
        await using var app = NewApp();
        var (alice, board) = await OwnerAsync(app);
        var bobId = Member(board, "Bob Lind");

        await RemoveAsync(alice, board.Id, bobId);
        await AddAsync(alice, board.Id, "bob@example.test");

        var after = await alice.BoardAsync(board.Id);
        Assert.Contains(bobId, after.Members.Select(m => m.UserId));
        Assert.DoesNotContain(bobId, after.Lists.SelectMany(l => l.Cards).SelectMany(c => c.AssigneeIds));
    }

    [Fact]
    public async Task The_owner_cannot_be_removed_and_only_members_can_be()
    {
        await using var app = NewApp();
        var (alice, board) = await OwnerAsync(app);

        var owner = await RemoveAsync(alice, board.Id, Member(board, "Alice Berg"));
        var stranger = await RemoveAsync(alice, board.Id, Guid.NewGuid());

        Assert.Equal(HttpStatusCode.BadRequest, owner.StatusCode);
        Assert.Contains(MemberMessages.OwnerStays, await owner.Content.ReadAsStringAsync(Ct));
        Assert.Equal(HttpStatusCode.NotFound, stranger.StatusCode);
        Assert.Equal(2, (await alice.BoardAsync(board.Id)).Members.Length);
    }
}
