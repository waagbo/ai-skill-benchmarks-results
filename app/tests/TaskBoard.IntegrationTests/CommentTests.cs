using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

public sealed class CommentTests(PostgresServer postgres)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private async Task<(BoardApp App, HttpClient Alice, HttpClient Bob, CardSummary Card)> StartAsync()
    {
        var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        var bob = await app.SignedInAsync(Clients.Bob);
        // A card without seeded comments.
        return (app, alice, bob, (await alice.RelaunchAsync()).Card("Accessibility audit"));
    }

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, Guid card, string text) =>
        client.PostAsJsonAsync($"/api/cards/{card}/comments", new AddCommentRequest(text), Ct);

    private static async Task<CommentDto[]> CommentsAsync(HttpClient client, Guid card) =>
        (await client.GetFromJsonAsync<CommentDto[]>($"/api/cards/{card}/comments", Ct))!;

    [Fact]
    public async Task Comments_are_listed_oldest_first_with_author_and_time()
    {
        var (app, alice, bob, card) = await StartAsync();
        await using var disposing = app;
        var start = DateTimeOffset.UtcNow.AddSeconds(-1);

        (await PostAsync(bob, card.Id, "  First\r\nsecond line ")).EnsureSuccessStatusCode();
        (await PostAsync(alice, card.Id, "Answer")).EnsureSuccessStatusCode();

        var comments = await CommentsAsync(alice, card.Id);
        Assert.Equal(["Bob Lind|First\nsecond line", "Alice Berg|Answer"], comments.Select(c => $"{c.AuthorName}|{c.Text}"));
        Assert.All(comments, c => Assert.InRange(c.CreatedAt, start, DateTimeOffset.UtcNow.AddSeconds(1)));
        // Bob reads the same; only what he may delete differs.
        Assert.Equal(
            comments.Select(c => c with { CanDelete = false }),
            (await CommentsAsync(bob, card.Id)).Select(c => c with { CanDelete = false }));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task An_empty_comment_is_refused(string? text)
    {
        var (app, alice, _, card) = await StartAsync();
        await using var disposing = app;

        Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync(alice, card.Id, text!)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync(alice, card.Id, new string('a', 2001))).StatusCode);
        Assert.Empty(await CommentsAsync(alice, card.Id));
    }

    [Fact]
    public async Task A_comment_does_not_raise_the_card_version()
    {
        var (app, alice, bob, card) = await StartAsync();
        await using var disposing = app;
        var opened = await alice.CardAsync(card.Id);

        (await PostAsync(bob, card.Id, "While you edit")).EnsureSuccessStatusCode();

        Assert.Equal(opened.Version, (await alice.CardAsync(card.Id)).Version);
        (await alice.SaveAsync(card.Id, opened.Unchanged() with { Title = "Saved" })).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task A_viewer_reads_comments_and_cannot_write_them()
    {
        var (app, alice, bob, card) = await StartAsync();
        await using var disposing = app;
        (await PostAsync(alice, card.Id, "Read this")).EnsureSuccessStatusCode();
        await app.SetRoleAsync(Clients.Bob, BoardRole.Viewer);

        Assert.Equal(HttpStatusCode.Forbidden, (await PostAsync(bob, card.Id, "x")).StatusCode);
        Assert.Equal("Read this", Assert.Single(await CommentsAsync(bob, card.Id)).Text);
    }

    [Fact]
    public async Task Comments_stay_with_an_archived_card_and_with_an_author_who_left()
    {
        var (app, alice, bob, card) = await StartAsync();
        await using var disposing = app;
        (await PostAsync(bob, card.Id, "From Bob")).EnsureSuccessStatusCode();
        var board = await alice.RelaunchAsync();
        var bobId = board.Members.Single(m => m.Name == "Bob Lind").UserId;
        (await alice.DeleteAsync($"/api/boards/{board.Id}/members/{bobId}", Ct)).EnsureSuccessStatusCode();
        var version = (await alice.CardAsync(card.Id)).Version;
        (await alice.PostAsJsonAsync($"/api/cards/{card.Id}/archive", new CardVersionRequest(version), Ct)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.NotFound, (await alice.GetAsync($"/api/cards/{card.Id}/comments", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(alice, card.Id, "x")).StatusCode);

        (await alice.PostAsJsonAsync($"/api/cards/{card.Id}/restore", new CardVersionRequest(version + 1), Ct)).EnsureSuccessStatusCode();

        Assert.Equal("Bob Lind", Assert.Single(await CommentsAsync(alice, card.Id)).AuthorName);
    }

    private static Task<HttpResponseMessage> DeleteAsync(HttpClient client, Guid comment) =>
        client.DeleteAsync($"/api/comments/{comment}", Ct);

    [Fact]
    public async Task Editors_delete_their_own_comments_and_the_owner_any()
    {
        var (app, alice, bob, card) = await StartAsync();
        await using var disposing = app;
        (await PostAsync(alice, card.Id, "Alice's")).EnsureSuccessStatusCode();
        (await PostAsync(bob, card.Id, "Bob's first")).EnsureSuccessStatusCode();
        (await PostAsync(bob, card.Id, "Bob's second")).EnsureSuccessStatusCode();
        var comments = await CommentsAsync(bob, card.Id);
        Assert.Equal([false, true, true], comments.Select(c => c.CanDelete));
        Assert.All(await CommentsAsync(alice, card.Id), c => Assert.True(c.CanDelete));
        var version = (await alice.CardAsync(card.Id)).Version;

        Assert.Equal(HttpStatusCode.Forbidden, (await DeleteAsync(bob, comments[0].Id)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await DeleteAsync(bob, comments[1].Id)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await DeleteAsync(alice, comments[2].Id)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await DeleteAsync(alice, comments[2].Id)).StatusCode);

        Assert.Equal("Alice's", Assert.Single(await CommentsAsync(alice, card.Id)).Text);
        Assert.Equal(version, (await alice.CardAsync(card.Id)).Version);
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BoardDbContext>();
        Assert.Equal(["Bob's first", "Bob's second"],
            await db.Comments.Where(c => c.DeletedAt != null).Select(c => c.Text).Order().ToListAsync(Ct));
    }

    [Fact]
    public async Task A_viewer_deletes_nothing_not_even_what_they_wrote_as_an_editor()
    {
        var (app, _, bob, card) = await StartAsync();
        await using var disposing = app;
        (await PostAsync(bob, card.Id, "Written as editor")).EnsureSuccessStatusCode();
        await app.SetRoleAsync(Clients.Bob, BoardRole.Viewer);
        var comment = Assert.Single(await CommentsAsync(bob, card.Id));

        Assert.False(comment.CanDelete);
        Assert.Equal(HttpStatusCode.Forbidden, (await DeleteAsync(bob, comment.Id)).StatusCode);
        Assert.Single(await CommentsAsync(bob, card.Id));
    }

    [Fact]
    public async Task The_board_counts_the_comments_that_are_not_deleted()
    {
        var (app, alice, _, card) = await StartAsync();
        await using var disposing = app;
        Assert.Equal(0, card.CommentCount);
        (await PostAsync(alice, card.Id, "One")).EnsureSuccessStatusCode();
        (await PostAsync(alice, card.Id, "Two")).EnsureSuccessStatusCode();
        (await PostAsync(alice, card.Id, "Three")).EnsureSuccessStatusCode();
        (await DeleteAsync(alice, (await CommentsAsync(alice, card.Id))[1].Id)).EnsureSuccessStatusCode();

        Assert.Equal(2, (await alice.RelaunchAsync()).Card(card.Title).CommentCount);

        var version = (await alice.CardAsync(card.Id)).Version;
        (await alice.PostAsJsonAsync($"/api/cards/{card.Id}/archive", new CardVersionRequest(version), Ct)).EnsureSuccessStatusCode();
        (await alice.PostAsJsonAsync($"/api/cards/{card.Id}/restore", new CardVersionRequest(version + 1), Ct)).EnsureSuccessStatusCode();

        Assert.Equal(2, (await alice.RelaunchAsync()).Card(card.Title).CommentCount);
    }
}
