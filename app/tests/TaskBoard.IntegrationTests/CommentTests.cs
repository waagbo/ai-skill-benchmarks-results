using System.Net;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Npgsql;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public sealed class CommentTests(AppFixture app)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private async Task<(TestBoard Board, Guid Card)> BoardWithCardAsync()
    {
        var board = await TestBoard.CreateAsync(app.Server, "To do", "Done");
        return (board, await board.AddCardAsync("To do", "Talk about it"));
    }

    private static string Comments(TestBoard board, Guid card) => $"{board.Url}/cards/{card}/comments";

    private static Task<HttpResponseMessage> WriteAsync(Browser who, TestBoard board, Guid card, string? text) =>
        who.SendAsync(HttpMethod.Post, Comments(board, card), new CreateCommentRequest(text!));

    private static Task<HttpResponseMessage> DeleteAsync(Browser who, TestBoard board, Guid card, Guid comment) =>
        who.SendAsync(HttpMethod.Delete, $"{Comments(board, card)}/{comment}");

    private static async Task<IReadOnlyList<string>> TextsAsync(TestBoard board, Guid card) =>
        [.. (await board.OpenAsync(card)).Comments.Select(c => c.Text)];

    [Fact]
    public async Task A_comment_is_stored_with_the_author_and_time_of_the_server_and_its_line_breaks()
    {
        var time = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var server = new WebServer(
            app.ConnectionString,
            builder => builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(time)));
        using var board = await TestBoard.CreateAsync(server, "To do");
        var card = await board.AddCardAsync("To do", "Talk about it");
        using var member = await board.AddMemberAsync(server, "Mia Member");

        var first = await (await WriteAsync(board.Owner, board, card, "  First line\nsecond line\n")).IdAsync();
        time.Advance(TimeSpan.FromMinutes(1));
        await (await WriteAsync(member.Browser, board, card, "<b>Second</b>")).IdAsync();

        var comments = (await member.Browser.GetAsync<CardDetailDto>($"{board.Url}/cards/{card}")).Comments;
        Assert.Equal(
            [("Olga Owner", "First line\nsecond line", false), ("Mia Member", "<b>Second</b>", true)],
            comments.Select(c => (c.AuthorName, c.Text, c.Mine)));
        Assert.Equal(first, comments[0].Id);
        Assert.Equal(TimeSpan.FromMinutes(1), comments[1].CreatedAt - comments[0].CreatedAt);
        Assert.InRange(time.GetUtcNow() - comments[1].CreatedAt, TimeSpan.Zero, TimeSpan.FromMilliseconds(1));
        Assert.Equal(2, (await board.CardAsync("Talk about it")).CommentCount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \n \n ")]
    [InlineData("a\0b")]
    public async Task An_empty_comment_is_refused(string? text)
    {
        var (board, card) = await BoardWithCardAsync();
        using var _ = board;

        var response = await WriteAsync(board.Owner, board, card, text);

        Assert.Equal((HttpStatusCode.BadRequest, ErrorCodes.Invalid), await response.RefusalAsync());
        Assert.Empty(await TextsAsync(board, card));
    }

    [Fact]
    public async Task A_comment_has_up_to_2000_characters()
    {
        var (board, card) = await BoardWithCardAsync();
        using var _ = board;

        var longest = await WriteAsync(board.Owner, board, card, new string('x', 2000));
        var tooLong = await WriteAsync(board.Owner, board, card, new string('x', 2001));

        await longest.IdAsync();
        Assert.Equal((HttpStatusCode.BadRequest, ErrorCodes.Invalid), await tooLong.RefusalAsync());
        Assert.Single(await TextsAsync(board, card));
    }

    [Fact]
    public async Task Writing_and_deleting_a_comment_leaves_an_open_card_able_to_save_and_drag()
    {
        var (board, card) = await BoardWithCardAsync();
        using var _ = board;
        var opened = await board.OpenAsync(card);
        var placement = (await board.CardAsync("Talk about it")).Placement;

        var comment = await (await WriteAsync(board.Owner, board, card, "Meanwhile")).IdAsync();
        (await DeleteAsync(board.Owner, board, card, comment)).EnsureSuccessStatusCode();
        await (await WriteAsync(board.Owner, board, card, "Again")).IdAsync();

        (await board.SaveAsync(card, opened.Unchanged() with { Title = "Talked about" })).EnsureSuccessStatusCode();
        // A save that keeps the list keeps the placement, so this drag is one from before the comments.
        (await board.DragAsync("Talked about", "Done", placement: placement)).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task An_editor_deletes_own_comments_and_the_owner_any_and_deleted_ones_stay_stored()
    {
        var (board, card) = await BoardWithCardAsync();
        using var _ = board;
        using var member = await board.AddMemberAsync(app.Server, "Mia Member");
        var owners = await (await WriteAsync(board.Owner, board, card, "Owner's")).IdAsync();
        var mine = await (await WriteAsync(member.Browser, board, card, "Mine")).IdAsync();
        var another = await (await WriteAsync(member.Browser, board, card, "Another")).IdAsync();

        var notTheirs = await DeleteAsync(member.Browser, board, card, owners);
        var own = await DeleteAsync(member.Browser, board, card, mine);
        var again = await DeleteAsync(board.Owner, board, card, mine);
        var byOwner = await DeleteAsync(board.Owner, board, card, another);

        Assert.Equal((HttpStatusCode.Forbidden, ErrorCodes.NotYourComment), await notTheirs.RefusalAsync());
        Assert.Equal(HttpStatusCode.NoContent, own.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, again.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, byOwner.StatusCode);
        Assert.Equal(["Owner's"], await TextsAsync(board, card));
        Assert.Equal(1, (await board.CardAsync("Talk about it")).CommentCount);

        await using var connection = new NpgsqlConnection(app.ConnectionString);
        await connection.OpenAsync(Cancellation);
        await using var command = new NpgsqlCommand(
            $"""SELECT count(*) FROM "Comments" WHERE "CardId" = '{card}'""", connection);
        Assert.Equal(3L, await command.ExecuteScalarAsync(Cancellation));
    }

    [Fact]
    public async Task On_an_archived_card_comments_are_read_and_not_written_or_deleted()
    {
        var (board, card) = await BoardWithCardAsync();
        using var _ = board;
        var comment = await (await WriteAsync(board.Owner, board, card, "Before")).IdAsync();
        (await board.ArchiveAsync(card)).EnsureSuccessStatusCode();

        var write = await WriteAsync(board.Owner, board, card, "After");
        var delete = await DeleteAsync(board.Owner, board, card, comment);

        Assert.Equal((HttpStatusCode.Conflict, ErrorCodes.CardArchived), await write.RefusalAsync());
        Assert.Equal((HttpStatusCode.Conflict, ErrorCodes.CardArchived), await delete.RefusalAsync());
        Assert.Equal(["Before"], await TextsAsync(board, card));
    }

    [Fact]
    public async Task The_comments_of_someone_who_was_removed_stay_with_their_name()
    {
        var (board, card) = await BoardWithCardAsync();
        using var _ = board;
        using var member = await board.AddMemberAsync(app.Server, "Mia Member");
        await (await WriteAsync(member.Browser, board, card, "I was here")).IdAsync();

        (await board.Owner.SendAsync(HttpMethod.Delete, $"{board.Url}/members/{member.Id}")).EnsureSuccessStatusCode();

        Assert.Equal(
            [("Mia Member", "I was here")],
            (await board.OpenAsync(card)).Comments.Select(c => (c.AuthorName, c.Text)));
    }

    [Fact]
    public async Task A_card_or_comment_of_another_board_or_card_is_not_found()
    {
        var (board, card) = await BoardWithCardAsync();
        var (other, theirs) = await BoardWithCardAsync();
        using var _ = board;
        using var __ = other;
        var comment = await (await WriteAsync(other.Owner, other, theirs, "Theirs")).IdAsync();

        var write = await WriteAsync(board.Owner, board, theirs, "Mine");
        var delete = await DeleteAsync(board.Owner, board, card, comment);
        var through = await DeleteAsync(board.Owner, board, theirs, comment);

        Assert.Equal((HttpStatusCode.NotFound, ErrorCodes.NotFound), await write.RefusalAsync());
        Assert.Equal((HttpStatusCode.NotFound, ErrorCodes.NotFound), await delete.RefusalAsync());
        Assert.Equal((HttpStatusCode.NotFound, ErrorCodes.NotFound), await through.RefusalAsync());
        Assert.Equal(["Theirs"], await TextsAsync(other, theirs));
    }
}
