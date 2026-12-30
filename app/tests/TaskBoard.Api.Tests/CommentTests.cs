using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Api.Tests.Infrastructure;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Api.Tests;

/// <summary>Comments are stored one at a time, as soon as they are submitted.</summary>
public sealed class CommentTests(TaskBoardApp app, PostgresServer postgres) : IClassFixture<TaskBoardApp>
{
    private readonly CancellationToken cancel = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Comments_are_read_oldest_first_each_with_its_author_time_and_text()
    {
        var (alice, browser, board, card) = await NewCardAsync("Alice Berg");
        var (bob, bobs) = await app.SignInNewUserAsync("Bob Lind");
        await app.AddMemberAsync(board, bob);
        var before = DateTimeOffset.UtcNow.AddSeconds(-1);

        var first = await bobs.AddCommentAsync(board, card.Id, "  The price is <b>missing</b>.\nIn the third plan. \n\n");
        var second = await browser.AddCommentAsync(board, card.Id, "Added.");

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        var comments = await browser.GetCommentsAsync(board, card.Id);
        Assert.Equal(
            [
                (bob.Id, "Bob Lind", "The price is <b>missing</b>.\nIn the third plan."),
                (alice.Id, "Alice Berg", "Added."),
            ],
            comments.Select(c => (c.AuthorId, c.AuthorName, c.Text)));
        Assert.All(comments, c => Assert.InRange(c.WrittenAt, before, DateTimeOffset.UtcNow.AddSeconds(1)));
        Assert.Equal(comments[0], await first.Content.ReadFromJsonAsync<CommentDto>(cancel));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(AddCommentRequest.TextMaxLength + 1)]
    public async Task An_empty_or_over_long_Comment_is_refused(int length)
    {
        var (_, browser, board, card) = await NewCardAsync();

        var response = await browser.AddCommentAsync(board, card.Id, " \n" + new string('x', length) + "\n ");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(await browser.GetCommentsAsync(board, card.Id));
    }

    [Fact]
    public async Task A_Comment_of_the_greatest_length_is_taken_white_space_around_it_not_counted()
    {
        var (_, browser, board, card) = await NewCardAsync();
        var text = new string('x', AddCommentRequest.TextMaxLength);

        var response = await browser.AddCommentAsync(board, card.Id, $"\n {text} \n");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(text, Assert.Single(await browser.GetCommentsAsync(board, card.Id)).Text);
    }

    [Fact]
    public async Task A_Card_that_is_no_longer_on_the_Board_takes_no_Comment()
    {
        var (_, browser, board, card) = await NewCardAsync();
        (await browser.ArchiveCardAsync(board, card)).EnsureSuccessStatusCode();

        var response = await browser.AddCommentAsync(board, card.Id, "Too late");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task The_Card_of_another_Board_is_not_found_through_this_one()
    {
        var (_, browser, board, card) = await NewCardAsync();
        var other = await browser.CreateBoardAsync("Other");

        var add = await browser.AddCommentAsync(other.Id, card.Id, "Through the wrong door");
        var read = await browser.GetAsync($"/api/boards/{other.Id}/cards/{card.Id}/comments", cancel);

        Assert.Equal(HttpStatusCode.NotFound, add.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, read.StatusCode);
        Assert.Empty(await browser.GetCommentsAsync(board, card.Id));
    }

    [Fact]
    public async Task A_User_who_is_not_a_Member_can_neither_read_nor_add_Comments()
    {
        var (_, browser, board, card) = await NewCardAsync();
        var (_, stranger) = await app.SignInNewUserAsync();

        var add = await stranger.AddCommentAsync(board, card.Id, "Let me in");
        var read = await stranger.GetAsync($"/api/boards/{board}/cards/{card.Id}/comments", cancel);

        Assert.Equal(HttpStatusCode.NotFound, add.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, read.StatusCode);
        Assert.Empty(await browser.GetCommentsAsync(board, card.Id));
    }

    [Fact]
    public async Task The_Board_and_the_Card_give_the_number_of_Comments_and_the_version_stays()
    {
        var (_, browser, board, card) = await NewCardAsync();
        var quiet = await browser.AddCardAsync(board, card.ListId, "Nothing said");

        await browser.AddCommentAsync(board, card.Id, "First");
        await browser.AddCommentAsync(board, card.Id, "Second");

        Assert.Equal(
            [(card.Id, 2, card.Version), (quiet.Id, 0, quiet.Version)],
            (await browser.GetCardsAsync(board, card.ListId)).Select(c => (c.Id, c.CommentCount, c.Version)));
        Assert.Equal(2, (await browser.GetCardAsync(board, card.Id)).CommentCount);
    }

    [Fact]
    public async Task A_Save_from_a_dialog_opened_before_a_Comment_is_not_refused()
    {
        var (_, browser, board, card) = await NewCardAsync();
        await browser.AddCommentAsync(board, card.Id, "While you were typing");

        var response = await browser.SaveCardAsync(
            board, card.Id, SaveCardRequest.From(card) with { Title = "Renamed" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Single(await browser.GetCommentsAsync(board, card.Id));
    }

    [Fact]
    public async Task The_Comments_of_a_removed_Member_stay_with_their_name()
    {
        var (_, browser, board, card) = await NewCardAsync();
        var (bob, bobs) = await app.SignInNewUserAsync("Bob Lind");
        await app.AddMemberAsync(board, bob);
        await bobs.AddCommentAsync(board, card.Id, "Before I go");

        (await browser.DeleteAsync($"/api/boards/{board}/members/{bob.Id}", cancel)).EnsureSuccessStatusCode();

        var comment = Assert.Single(await browser.GetCommentsAsync(board, card.Id));
        Assert.Equal((bob.Id, "Bob Lind", "Before I go"), (comment.AuthorId, comment.AuthorName, comment.Text));
    }

    [Fact]
    public async Task An_Editor_deletes_their_own_Comment_which_goes_from_view_and_count_and_the_version_stays()
    {
        var (_, browser, board, card) = await NewCardAsync();
        var (bob, bobs) = await app.SignInNewUserAsync();
        await app.AddMemberAsync(board, bob);
        await browser.AddCommentAsync(board, card.Id, "Stays");
        await bobs.AddCommentAsync(board, card.Id, "A mistake");
        var mistake = (await bobs.GetCommentsAsync(board, card.Id))[1];

        var response = await bobs.DeleteCommentAsync(board, card.Id, mistake.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["Stays"], (await browser.GetCommentsAsync(board, card.Id)).Select(c => c.Text));
        var after = await browser.GetCardAsync(board, card.Id);
        Assert.Equal((1, card.Version), (after.CommentCount, after.Version));
    }

    [Fact]
    public async Task The_Owner_deletes_the_Comment_of_another()
    {
        var (_, browser, board, card) = await NewCardAsync();
        var (bob, bobs) = await app.SignInNewUserAsync();
        await app.AddMemberAsync(board, bob);
        await bobs.AddCommentAsync(board, card.Id, "Off topic");
        var comment = Assert.Single(await browser.GetCommentsAsync(board, card.Id));

        var response = await browser.DeleteCommentAsync(board, card.Id, comment.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await bobs.GetCommentsAsync(board, card.Id));
    }

    [Fact]
    public async Task An_Editor_is_refused_the_Comment_of_another()
    {
        var (_, browser, board, card) = await NewCardAsync();
        var (bob, bobs) = await app.SignInNewUserAsync();
        await app.AddMemberAsync(board, bob);
        await browser.AddCommentAsync(board, card.Id, "The Owner's");
        var comment = Assert.Single(await bobs.GetCommentsAsync(board, card.Id));

        var response = await bobs.DeleteCommentAsync(board, card.Id, comment.Id);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal([comment], await browser.GetCommentsAsync(board, card.Id));
    }

    [Fact]
    public async Task An_author_made_a_Viewer_is_refused_their_own_Comment()
    {
        var (_, browser, board, card) = await NewCardAsync();
        var (bob, bobs) = await app.SignInNewUserAsync();
        await app.AddMemberAsync(board, bob);
        await bobs.AddCommentAsync(board, card.Id, "While I could");
        var comment = Assert.Single(await bobs.GetCommentsAsync(board, card.Id));
        (await browser.PutAsJsonAsync(
            $"/api/boards/{board}/members/{bob.Id}", new ChangeRoleRequest(BoardRole.Viewer), cancel))
            .EnsureSuccessStatusCode();

        var response = await bobs.DeleteCommentAsync(board, card.Id, comment.Id);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal([comment], await browser.GetCommentsAsync(board, card.Id));
    }

    [Fact]
    public async Task A_User_who_is_not_a_Member_finds_no_Comment_to_delete()
    {
        var (_, browser, board, card) = await NewCardAsync();
        var (_, stranger) = await app.SignInNewUserAsync();
        await browser.AddCommentAsync(board, card.Id, "Ours");
        var comment = Assert.Single(await browser.GetCommentsAsync(board, card.Id));

        var response = await stranger.DeleteCommentAsync(board, card.Id, comment.Id);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal([comment], await browser.GetCommentsAsync(board, card.Id));
    }

    [Fact]
    public async Task A_Comment_is_found_only_through_its_own_Card_on_its_own_Board_while_the_Card_is_on_it()
    {
        var (_, browser, board, card) = await NewCardAsync();
        var neighbour = await browser.AddCardAsync(board, card.ListId, "Neighbour");
        var other = await browser.CreateBoardAsync("Other");
        await browser.AddCommentAsync(board, card.Id, "Here");
        var comment = Assert.Single(await browser.GetCommentsAsync(board, card.Id));

        var throughAnotherBoard = await browser.DeleteCommentAsync(other.Id, card.Id, comment.Id);
        var throughAnotherCard = await browser.DeleteCommentAsync(board, neighbour.Id, comment.Id);
        (await browser.ArchiveCardAsync(board, card)).EnsureSuccessStatusCode();
        var fromAnArchivedCard = await browser.DeleteCommentAsync(board, card.Id, comment.Id);

        Assert.All(
            [throughAnotherBoard, throughAnotherCard, fromAnArchivedCard],
            response => Assert.Equal(HttpStatusCode.NotFound, response.StatusCode));
        (await browser.RestoreCardAsync(board, card.Id)).EnsureSuccessStatusCode();
        Assert.Equal([comment], await browser.GetCommentsAsync(board, card.Id));
    }

    [Fact]
    public async Task A_Deleted_comment_stays_stored_and_cannot_be_deleted_again()
    {
        var (_, browser, board, card) = await NewCardAsync();
        await browser.AddCommentAsync(board, card.Id, "Kept");
        var comment = Assert.Single(await browser.GetCommentsAsync(board, card.Id));
        (await browser.DeleteCommentAsync(board, card.Id, comment.Id)).EnsureSuccessStatusCode();

        var again = await browser.DeleteCommentAsync(board, card.Id, comment.Id);

        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
        // The app offers no way to see it, so the database is what says that it is still there (ADR-0001).
        await using var scope = app.Services.CreateAsyncScope();
        var stored = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Comments
            .SingleAsync(c => c.Id == comment.Id, cancel);
        Assert.Equal("Kept", stored.Text);
        Assert.NotNull(stored.DeletedAt);
    }

    [Fact]
    public async Task The_seeded_pricing_page_has_the_two_Comments_Bobs_first()
    {
        await using var seeded = new SeededTaskBoardApp(postgres);
        var alice = await seeded.SignInAsync("alice@example.test");
        var tile = Assert.Single((await alice.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);
        var board = (await alice.GetFromJsonAsync<BoardDto>($"/api/boards/{tile.Id}", cancel))!;

        var card = Assert.Single(board.Cards, c => c.CommentCount > 0);
        var comments = await alice.GetCommentsAsync(board.Id, card.Id);

        Assert.Equal("Design the pricing page", card.Title);
        Assert.Equal(
            [
                ("Bob Lind", "The yearly price is missing in the third plan."),
                ("Alice Berg", "Added. Can you check the wording?"),
            ],
            comments.Select(c => (c.AuthorName, c.Text)));
        Assert.True(comments[0].WrittenAt < comments[1].WrittenAt);
    }

    private async Task<(UserDto User, HttpClient Browser, Guid Board, CardDto Card)> NewCardAsync(
        string name = "Test User")
    {
        var (user, browser) = await app.SignInNewUserAsync(name);
        var board = await browser.CreateBoardAsync();
        var list = await browser.AddListAsync(board.Id);
        return (user, browser, board.Id, await browser.AddCardAsync(board.Id, list.Id));
    }
}
