using System.Net;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Client;
using TaskBoard.Client.Pages;
using TaskBoard.Shared;

namespace TaskBoard.ComponentTests;

public abstract class CommentTest : CardDialogTest
{
    protected static readonly CommentDto Question = new(
        Guid.Parse("00000000-0000-0000-0000-0000000000e1"), "Which plan?\nThe third?", "Bob Lind", 1,
        new DateTimeOffset(2026, 12, 27, 23, 30, 0, TimeSpan.Zero), false);

    protected static readonly CommentDto Answer = new(
        Guid.Parse("00000000-0000-0000-0000-0000000000e2"), "<b>The third.</b>", "Alice Berg", 0,
        new DateTimeOffset(2026, 12, 28, 9, 5, 0, TimeSpan.Zero), true);

    protected static readonly string CommentsUrl = $"{CardUrl}/comments";

    protected static CardDetailDto With(params CommentDto[] comments) => Detail with { Comments = comments };

    protected static string[] Comments(IRenderedComponent<BoardPage> screen) =>
        [.. screen.FindAll($"{Id("comment")} .comment-text").Select(c => c.TextContent)];

    protected static void TypeComment(IRenderedComponent<BoardPage> screen, string text) =>
        screen.Type(Id("comment-input"), text);

    protected static void Post(IRenderedComponent<BoardPage> screen) => screen.Find(Id("comment-submit")).Click();

    protected static string CommentText(IRenderedComponent<BoardPage> screen) =>
        screen.Find(Id("comment-input")).GetAttribute("value") ?? "";

    protected static string CommentAlert(IRenderedComponent<BoardPage> screen) =>
        screen.Find(".comments [role=alert]").Text();
}

public sealed class CommentTests : CommentTest
{
    [Fact]
    public void Comments_show_oldest_first_with_author_and_the_time_where_the_reader_is()
    {
        Time.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("east", TimeSpan.FromHours(2), "East", "East"));

        var screen = OpenCard(With(Question, Answer));

        Assert.Equal(["Which plan?\nThe third?", "<b>The third.</b>"], Comments(screen));
        Assert.Equal(["Bob Lind", "Alice Berg"], screen.FindAll(".comment-author").Select(a => a.Text()));
        Assert.Equal(["28 Dec 2026, 01:30", "28 Dec 2026, 11:05"], screen.FindAll(".comment time").Select(t => t.Text()));
        Assert.Contains("Bob Lind", screen.FindAll(Id("comment"))[0].TextContent);
        Assert.Empty(screen.FindAll(".no-comments"));
    }

    [Fact]
    public void A_card_without_comments_says_so()
    {
        var screen = OpenCard();

        Assert.Equal("No comments yet.", screen.Find(".no-comments").Text());
        Assert.Empty(screen.FindAll(Id("comment")));
    }

    [Fact]
    public void A_posted_comment_is_sent_at_once_and_the_other_changes_stay()
    {
        var screen = OpenCard();
        Server.On("POST " + CommentsUrl, HttpStatusCode.Created, new CreatedDto(Answer.Id));
        screen.Type(Id("card-dialog-title"), "Typed title");
        TypeComment(screen, "<b>The third.</b>");
        Server.Get(CardUrl, With(Answer));
        var before = FocusMoves;

        Post(screen);

        screen.WaitForAssertion(() => Assert.Equal(["<b>The third.</b>"], Comments(screen)));
        Assert.Equal("<b>The third.</b>", Server.BodyOf("POST " + CommentsUrl).GetProperty("text").GetString());
        Assert.Equal("", CommentText(screen));
        Assert.Equal("Typed title", Value(screen, "card-dialog-title"));
        Assert.True(IsOpen(screen));
        screen.WaitForAssertion(() => Assert.True(FocusMoves > before));
    }

    [Fact]
    public void While_a_comment_is_posted_the_dialog_takes_no_input()
    {
        var screen = OpenCard();
        var held = Server.Hold("POST " + CommentsUrl);
        TypeComment(screen, "Slow");

        Post(screen);

        screen.WaitForAssertion(() => Assert.True(screen.Find(Id("comment-input")).IsOff()));
        Assert.True(screen.Find(Id("comment-submit")).IsOff());
        Assert.True(screen.Find(Id("card-dialog-save")).IsOff());
        held.Answer(HttpStatusCode.Created, new CreatedDto(Guid.NewGuid()));
        screen.WaitForAssertion(() => Assert.False(screen.Find(Id("comment-input")).IsOff()));
    }

    [Fact]
    public void A_comment_that_is_not_stored_stays_with_the_reason()
    {
        var screen = OpenCard();
        Server.Break("POST " + CommentsUrl);
        TypeComment(screen, "Keep me");

        Post(screen);

        screen.WaitForAssertion(() => Assert.Contains("did not answer", CommentAlert(screen)));
        Assert.Equal("Keep me", CommentText(screen));
    }

    [Fact]
    public void A_comment_that_breaks_the_limits_is_explained_and_not_sent()
    {
        var screen = OpenCard();
        TypeComment(screen, "  ");

        Post(screen);

        Assert.Contains("A comment cannot be empty.", CommentAlert(screen));
        Assert.Empty(Server.Changes);
    }

    [Fact]
    public void Save_is_refused_while_a_comment_is_typed_and_not_posted()
    {
        var screen = OpenCard();
        TypeComment(screen, "Not yet");
        Assert.True(Services.GetRequiredService<UnsavedInput>().Any);

        Save(screen);

        Assert.Contains("Post your comment or clear it before you save.", Alert(screen));
        Assert.Empty(Server.Changes);
        Assert.Equal("Not yet", CommentText(screen));
    }

    [Fact]
    public void Deleting_a_comment_asks_first()
    {
        var screen = OpenCard(With(Question, Answer));
        screen.Type(Id("card-dialog-title"), "Typed title");
        Server.On($"DELETE {CommentsUrl}/{Question.Id}");

        screen.FindAll(".delete-comment")[0].Click();
        Assert.Contains("Delete this comment?", screen.FindAll(Id("comment"))[0].Text());
        screen.Find(".keep-comment").Click();
        Assert.Empty(Server.Changes);
        Server.Get(CardUrl, With(Answer));
        screen.FindAll(".delete-comment")[0].Click();
        screen.Find(".confirm-delete-comment").Click();

        screen.WaitForAssertion(() => Assert.Equal(["<b>The third.</b>"], Comments(screen)));
        Assert.Equal([$"DELETE {CommentsUrl}/{Question.Id}"], Server.Changes);
        Assert.Equal("Typed title", Value(screen, "card-dialog-title"));
    }

    [Fact]
    public void An_editor_can_delete_only_their_own_comments()
    {
        var screen = OpenCard(With(Question, Answer), Sample.Default() with { Role = BoardRole.Editor });

        Assert.Empty(screen.FindAll(Id("comment"))[0].QuerySelectorAll(".delete-comment"));
        Assert.Single(screen.FindAll(Id("comment"))[1].QuerySelectorAll(".delete-comment"));
    }

    [Fact]
    public void On_an_archived_card_comments_are_only_read()
    {
        var screen = OpenCard(With(Question) with { Archived = true });

        Assert.Single(Comments(screen));
        Assert.Empty(screen.FindAll(Id("comment-input")));
        Assert.Empty(screen.FindAll(Id("comment-submit")));
        Assert.Empty(screen.FindAll(".delete-comment"));
    }

    [Fact]
    public void A_card_shows_its_number_of_comments_only_when_it_has_any()
    {
        var board = Sample.Board(new ListDto(Sample.Doing, "In progress",
            [Sample.Blog with { CommentCount = 2 }, Sample.Quotes]));

        var screen = Open(board);

        Assert.Equal("2", Card(screen, Sample.Blog).QuerySelector(Id("card-comment-count"))!.Text());
        Assert.Null(Card(screen, Sample.Quotes).QuerySelector(Id("card-comment-count")));
    }
}
