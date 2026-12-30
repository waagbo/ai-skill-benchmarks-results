using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Api.Tests.Infrastructure;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Api.Tests;

public sealed class CommentTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private readonly CancellationToken cancel = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Comments_on_a_Card_are_listed_oldest_first_with_their_authors_and_times()
    {
        var (alice, alices) = await app.SignInNewUserAsync("Alice");
        var (bob, bobs) = await app.SignInNewUserAsync("Bob");
        var (board, card) = await NewCardAsync(alices);
        await app.AddMemberAsync(board, bob);
        var before = DateTimeOffset.UtcNow.AddSeconds(-1);

        var first = await bobs.AddCommentAsync(board, card.Id, "The yearly price is missing.");
        var second = await alices.AddCommentAsync(board, card.Id, "Added.\nCan you check the wording?");

        var comments = await alices.GetCommentsAsync(board, card.Id);
        Assert.Equal([first, second], comments);
        Assert.Equal(
            [
                (bob.Id, "Bob", "The yearly price is missing."),
                (alice.Id, "Alice", "Added.\nCan you check the wording?"),
            ],
            comments.Select(c => (c.AuthorId, c.AuthorName, c.Text)));
        Assert.All(comments, c => Assert.InRange(c.WrittenAt, before, DateTimeOffset.UtcNow.AddSeconds(1)));
    }

    [Fact]
    public async Task Surrounding_blank_space_is_trimmed_off_a_Comment()
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var (board, card) = await NewCardAsync(browser);

        var comment = await browser.AddCommentAsync(board, card.Id, " \n  Two\n\nparagraphs  \n\n");

        Assert.Equal("Two\n\nparagraphs", comment.Text);
        Assert.Equal([comment], await browser.GetCommentsAsync(board, card.Id));
    }

    [Fact]
    public async Task A_Comment_has_at_most_2000_characters_once_trimmed()
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var (board, card) = await NewCardAsync(browser);
        var longest = new string('x', 2000);

        var comment = await browser.AddCommentAsync(board, card.Id, $"  {longest}\n");

        Assert.Equal(longest, comment.Text);
    }

    [Theory]
    [InlineData("", 0, "Enter a comment.")]
    [InlineData(" \n\t ", 0, "Enter a comment.")]
    [InlineData("", 2001, "A comment has at most 2000 characters.")]
    public async Task A_blank_or_too_long_Comment_is_refused_and_not_stored(string text, int length, string why)
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var (board, card) = await NewCardAsync(browser);

        var response = await browser.PostCommentAsync(board, card.Id, text + new string('x', length));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(why, (await response.Content.ReadFromJsonAsync<ProblemDetails>(cancel))!.Detail);
        Assert.Empty(await browser.GetCommentsAsync(board, card.Id));
    }

    [Fact]
    public async Task The_Board_has_each_Cards_number_of_Comments()
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var (board, card) = await NewCardAsync(browser);
        var quiet = await browser.AddCardAsync(board, card.ListId, "Nothing said");

        await browser.AddCommentAsync(board, card.Id);
        await browser.AddCommentAsync(board, card.Id);

        var cards = (await browser.GetFromJsonAsync<BoardDto>($"/api/boards/{board}", cancel))!.Cards;
        Assert.Equal([(card.Id, 2), (quiet.Id, 0)], cards.Select(c => (c.Id, c.CommentCount)));
        Assert.Equal(2, (await browser.GetCardAsync(board, card.Id)).CommentCount);
    }

    [Fact]
    public async Task A_Deleted_comment_is_neither_listed_nor_counted_but_is_still_stored()
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var (board, card) = await NewCardAsync(browser);
        var kept = await browser.AddCommentAsync(board, card.Id);
        var deleted = await browser.AddCommentAsync(board, card.Id, "Wrong card, sorry");

        var response = await browser.DeleteCommentAsync(board, card.Id, deleted.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal([kept], await browser.GetCommentsAsync(board, card.Id));
        var after = await browser.GetCardAsync(board, card.Id);
        Assert.Equal(1, after.CommentCount);
        Assert.Equal(card.Version, after.Version);
        // No request gives a Deleted comment back, so only the database can show that it is kept.
        await using var scope = app.Services.CreateAsyncScope();
        var stored = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Comments
            .SingleAsync(c => c.Id == deleted.Id, cancel);
        Assert.Equal("Wrong card, sorry", stored.Text);
    }

    [Fact]
    public async Task The_Owner_deletes_anyones_Comment_and_an_Editor_only_their_own()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (editor, editors) = await app.SignInNewUserAsync();
        var (other, others) = await app.SignInNewUserAsync();
        var (board, card) = await NewCardAsync(owner);
        await app.AddMemberAsync(board, editor);
        await app.AddMemberAsync(board, other);
        var owners = await owner.AddCommentAsync(board, card.Id);
        var theirs = await others.AddCommentAsync(board, card.Id);
        var mine = await editors.AddCommentAsync(board, card.Id);

        var refusedForOwners = await editors.DeleteCommentAsync(board, card.Id, owners.Id);
        var refusedForOthers = await editors.DeleteCommentAsync(board, card.Id, theirs.Id);
        var ofTheirOwn = await editors.DeleteCommentAsync(board, card.Id, mine.Id);
        var left = await owner.GetCommentsAsync(board, card.Id);
        var byTheOwner = await owner.DeleteCommentAsync(board, card.Id, theirs.Id);

        Assert.Equal(HttpStatusCode.Forbidden, refusedForOwners.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, refusedForOthers.StatusCode);
        Assert.Equal(
            "Only its author or the board's owner can delete a comment.",
            (await refusedForOthers.Content.ReadFromJsonAsync<ProblemDetails>(cancel))!.Detail);
        Assert.Equal(HttpStatusCode.NoContent, ofTheirOwn.StatusCode);
        Assert.Equal([owners, theirs], left);
        Assert.Equal(HttpStatusCode.NoContent, byTheOwner.StatusCode);
        Assert.Equal([owners], await owner.GetCommentsAsync(board, card.Id));
    }

    [Fact]
    public async Task A_Viewer_cannot_delete_even_a_Comment_they_wrote_as_an_Editor()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (member, theirs) = await app.SignInNewUserAsync();
        var (board, card) = await NewCardAsync(owner);
        await app.AddMemberAsync(board, member);
        var comment = await theirs.AddCommentAsync(board, card.Id);
        (await owner.PutAsJsonAsync(
            $"/api/boards/{board}/members/{member.Id}", new ChangeRoleRequest(BoardRole.Viewer), cancel))
            .EnsureSuccessStatusCode();

        var refused = await theirs.DeleteCommentAsync(board, card.Id, comment.Id);

        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Equal([comment], await owner.GetCommentsAsync(board, card.Id));
    }

    [Fact]
    public async Task Deleting_a_Comment_that_is_already_deleted_counts_as_done()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (member, theirs) = await app.SignInNewUserAsync();
        var (board, card) = await NewCardAsync(owner);
        await app.AddMemberAsync(board, member);
        var comment = await theirs.AddCommentAsync(board, card.Id);
        (await owner.DeleteCommentAsync(board, card.Id, comment.Id)).EnsureSuccessStatusCode();

        var again = await theirs.DeleteCommentAsync(board, card.Id, comment.Id);

        Assert.Equal(HttpStatusCode.NoContent, again.StatusCode);
        Assert.Empty(await owner.GetCommentsAsync(board, card.Id));
    }

    [Fact]
    public async Task A_Comment_is_deleted_only_through_the_Board_and_Card_it_is_on()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (_, stranger) = await app.SignInNewUserAsync();
        var (board, card) = await NewCardAsync(owner);
        var comment = await owner.AddCommentAsync(board, card.Id);
        var otherCard = await owner.AddCardAsync(board, card.ListId, "Another");
        var (theirBoard, theirCard) = await NewCardAsync(stranger);

        var asStranger = await stranger.DeleteCommentAsync(board, card.Id, comment.Id);
        var throughTheirBoard = await stranger.DeleteCommentAsync(theirBoard, card.Id, comment.Id);
        var throughTheirCard = await stranger.DeleteCommentAsync(theirBoard, theirCard.Id, comment.Id);
        var throughAnotherCard = await owner.DeleteCommentAsync(board, otherCard.Id, comment.Id);
        var unknown = await owner.DeleteCommentAsync(board, card.Id, Guid.NewGuid());

        Assert.All(
            [asStranger, throughTheirBoard, throughTheirCard, throughAnotherCard, unknown],
            response => Assert.Equal(HttpStatusCode.NotFound, response.StatusCode));
        Assert.Equal([comment], await owner.GetCommentsAsync(board, card.Id));
    }

    [Fact]
    public async Task A_Comment_on_an_Archived_card_cannot_be_deleted()
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var (board, card) = await NewCardAsync(browser);
        var comment = await browser.AddCommentAsync(board, card.Id);
        (await browser.ArchiveCardAsync(board, card)).EnsureSuccessStatusCode();

        var refused = await browser.DeleteCommentAsync(board, card.Id, comment.Id);
        (await browser.RestoreCardAsync(board, card.Id)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.NotFound, refused.StatusCode);
        Assert.Equal([comment], await browser.GetCommentsAsync(board, card.Id));
    }

    [Fact]
    public async Task A_Comment_leaves_the_Cards_version_so_the_Card_can_still_be_saved_from_before_it()
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var (board, card) = await NewCardAsync(browser);

        await browser.AddCommentAsync(board, card.Id);

        Assert.Equal(card.Version, (await browser.GetCardAsync(board, card.Id)).Version);
        var save = await browser.SaveCardAsync(board, card.Id, SaveCardRequest.From(card) with { Title = "Renamed" });
        Assert.Equal(HttpStatusCode.NoContent, save.StatusCode);
    }

    [Fact]
    public async Task A_Comment_can_be_written_after_someone_else_has_changed_the_Card()
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var (board, card) = await NewCardAsync(browser);
        (await browser.SaveCardAsync(board, card.Id, SaveCardRequest.From(card) with { Title = "Renamed" }))
            .EnsureSuccessStatusCode();

        await browser.AddCommentAsync(board, card.Id);

        Assert.Single(await browser.GetCommentsAsync(board, card.Id));
    }

    [Fact]
    public async Task An_Archived_card_takes_no_Comment_and_has_its_Comments_again_when_restored()
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var (board, card) = await NewCardAsync(browser);
        var comment = await browser.AddCommentAsync(board, card.Id);
        (await browser.ArchiveCardAsync(board, card)).EnsureSuccessStatusCode();

        var refused = await browser.PostCommentAsync(board, card.Id, "Too late");
        var read = await browser.GetAsync(CommentTestData.CommentsPath(board, card.Id), cancel);
        (await browser.RestoreCardAsync(board, card.Id)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.NotFound, refused.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, read.StatusCode);
        Assert.Equal([comment], await browser.GetCommentsAsync(board, card.Id));
    }

    [Fact]
    public async Task The_Comments_of_someone_removed_from_the_Board_stay_with_their_name()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (member, theirs) = await app.SignInNewUserAsync("Mats");
        var (board, card) = await NewCardAsync(owner);
        await app.AddMemberAsync(board, member);
        var comment = await theirs.AddCommentAsync(board, card.Id);

        (await owner.DeleteAsync($"/api/boards/{board}/members/{member.Id}", cancel)).EnsureSuccessStatusCode();

        var kept = Assert.Single(await owner.GetCommentsAsync(board, card.Id));
        Assert.Equal(comment, kept);
        Assert.Equal("Mats", kept.AuthorName);
    }

    [Fact]
    public async Task A_Viewer_reads_Comments_and_cannot_write_one()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (viewer, browser) = await app.SignInNewUserAsync();
        var (board, card) = await NewCardAsync(owner);
        var comment = await owner.AddCommentAsync(board, card.Id);
        await app.AddMemberAsync(board, viewer, BoardRole.Viewer);

        var refused = await browser.PostCommentAsync(board, card.Id, "Just looking");

        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Equal([comment], await browser.GetCommentsAsync(board, card.Id));
    }

    [Fact]
    public async Task Someone_who_is_not_a_Member_can_neither_read_nor_write_Comments()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (_, stranger) = await app.SignInNewUserAsync();
        var (board, card) = await NewCardAsync(owner);
        var comment = await owner.AddCommentAsync(board, card.Id);
        var theirBoard = (await stranger.CreateBoardAsync()).Id;

        var read = await stranger.GetAsync(CommentTestData.CommentsPath(board, card.Id), cancel);
        var write = await stranger.PostCommentAsync(board, card.Id, "Let me in");
        // Nor through a Board of their own, which the Card is not on.
        var readAround = await stranger.GetAsync(CommentTestData.CommentsPath(theirBoard, card.Id), cancel);
        var writeAround = await stranger.PostCommentAsync(theirBoard, card.Id, "Let me in");

        Assert.All(
            [read, write, readAround, writeAround],
            response => Assert.Equal(HttpStatusCode.NotFound, response.StatusCode));
        Assert.Equal([comment], await owner.GetCommentsAsync(board, card.Id));
    }

    /// <summary>A new Board of the User signed in on this browser, with one Card.</summary>
    private static async Task<(Guid Board, CardDto Card)> NewCardAsync(HttpClient browser)
    {
        var board = (await browser.CreateBoardAsync()).Id;
        var list = await browser.AddListAsync(board);
        return (board, await browser.AddCardAsync(board, list.Id));
    }
}
