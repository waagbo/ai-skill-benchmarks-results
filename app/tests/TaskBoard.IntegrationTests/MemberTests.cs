using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.IntegrationTests;

public sealed class MemberTests(PostgresFixture postgres) : IAsyncLifetime
{
    private readonly TestApp _app = new(postgres);
    private HttpClient _alice = null!;
    private BoardDto _board = null!;

    public async ValueTask InitializeAsync()
    {
        _alice = await _app.SignInAsync(TestApp.Alice);
        _board = await _alice.SeededBoardAsync();
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private Task<HttpResponseMessage> AddAsync(string email, HttpClient? client = null) =>
        (client ?? _alice).PostAsJsonAsync($"/api/boards/{_board.Id}/members", new AddMemberRequest(email), Ct);

    private Task<HttpResponseMessage> RemoveAsync(string name, HttpClient? client = null) =>
        (client ?? _alice).DeleteAsync($"/api/boards/{_board.Id}/members/{_board.Members.Single(m => m.Name == name).Id}", Ct);

    [Fact]
    public async Task The_owner_adds_an_existing_user_by_email()
    {
        (await AddAsync(" Carol@Example.test ")).EnsureSuccessStatusCode();

        var carol = await _app.SignInAsync(TestApp.Carol);
        var board = await carol.SeededBoardAsync();
        Assert.Equal(["Alice Berg", "Bob Lind", "Carol Dahl"], board.Members.Select(m => m.Name));
    }

    [Theory]
    [InlineData("nobody@example.test", "no user")]
    [InlineData(TestApp.Bob, "already a member")]
    [InlineData("", "no user")]
    public async Task An_unknown_or_existing_address_is_explained(string email, string message)
    {
        var response = await AddAsync(email);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(message, await response.Content.ReadAsStringAsync(Ct), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task A_member_cannot_add_or_remove_members()
    {
        var bob = await _app.SignInAsync(TestApp.Bob);

        Assert.Equal(HttpStatusCode.Forbidden, (await AddAsync(TestApp.Carol, bob)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await RemoveAsync("Alice Berg", bob)).StatusCode);
    }

    [Fact]
    public async Task A_non_member_cannot_add_or_remove_members()
    {
        var carol = await _app.SignInAsync(TestApp.Carol);

        Assert.Equal(HttpStatusCode.NotFound, (await AddAsync(TestApp.Carol, carol)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await RemoveAsync("Bob Lind", carol)).StatusCode);
    }

    [Fact]
    public async Task The_owner_cannot_be_removed() =>
        Assert.Equal(HttpStatusCode.BadRequest, (await RemoveAsync("Alice Berg")).StatusCode);

    [Fact]
    public async Task A_removed_member_loses_access_and_assignments_at_once()
    {
        var bob = await _app.SignInAsync(TestApp.Bob);
        var before = _board.Card("Accessibility audit");

        (await RemoveAsync("Bob Lind")).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync($"/api/boards/{_board.Id}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync($"/api/cards/{before.Id}", Ct)).StatusCode);
        var board = await _alice.BoardAsync(_board.Id);
        var bobId = _board.Members.Single(m => m.Name == "Bob Lind").Id;
        Assert.DoesNotContain(board.Lists.SelectMany(l => l.Cards), c => c.AssigneeIds.Contains(bobId));
        // Cards that lost an assignee have changed, so an older dialog cannot silently overwrite them.
        Assert.Equal(before.Version + 1, board.Card(before.Title).Version);
        Assert.Equal(_board.Card("Write the redirect map").Version, board.Card("Write the redirect map").Version);
    }

    [Fact]
    public async Task A_member_added_again_does_not_get_old_assignments_back()
    {
        (await RemoveAsync("Bob Lind")).EnsureSuccessStatusCode();

        (await AddAsync(TestApp.Bob)).EnsureSuccessStatusCode();

        Assert.Empty((await _alice.BoardAsync(_board.Id)).Card("Accessibility audit").AssigneeIds);
    }
}
