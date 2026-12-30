using System.Net;
using AngleSharp.Dom;
using Bunit;
using TaskBoard.Client.Pages;
using TaskBoard.Shared;

namespace TaskBoard.ComponentTests;

public class MembersAndArchiveTests : BoardTest
{
    private static string[] Members(IRenderedComponent<BoardPage> screen) =>
        [.. screen.FindAll(".members li .name").Select(n => n.TextContent.Trim())];

    private static void AddMember(IRenderedComponent<BoardPage> screen, string email)
    {
        screen.Find("[aria-label='Email address of the new member']").Change(email);
        screen.Button("Add member").Click();
    }

    [Fact]
    public void Every_member_sees_who_the_members_are_and_only_the_owner_can_change_that()
    {
        var screen = Open(Sample.Board(owner: false));

        screen.Button("Members").Click();

        Assert.Equal(["Alice Berg", "Bob Lind"], Members(screen));
        Assert.Contains("Owner", screen.FindAll(".members li")[0].TextContent);
        Assert.False(screen.Has("[aria-label='Email address of the new member']"));
        Assert.False(screen.Has("[title='Remove Bob Lind']"));
        Assert.False(screen.Has("[title='Delete board']"));
    }

    [Fact]
    public void The_owner_adds_a_member_by_email_address()
    {
        var call = Sample.Call("POST", "members");
        Server.Done(call);
        var screen = Open();
        screen.Button("Members").Click();
        var carol = new MemberDto(Guid.NewGuid(), "Carol Dahl", false);
        Server.Answers(Sample.Read, Sample.Board() with { Members = [Sample.Alice, Sample.Bob, carol] });

        AddMember(screen, "carol@example.test");

        screen.WaitForAssertion(() => Assert.Equal(["Alice Berg", "Bob Lind", "Carol Dahl"], Members(screen)));
        Assert.Equal("carol@example.test", Server.Sent<AddMemberRequest>(call).Email);
        Assert.Equal("", screen.Find("[aria-label='Email address of the new member']").GetAttribute("value"));
    }

    [Fact]
    public void An_unknown_email_address_is_named_and_stays_in_the_field()
    {
        Server.Refuses(Sample.Call("POST", "members"), HttpStatusCode.Conflict, "unknown_email", "No user has the email address dave@example.test.");
        var screen = Open();
        screen.Button("Members").Click();

        AddMember(screen, "dave@example.test");

        screen.WaitForAssertion(() => Assert.Contains("No user has the email address dave@example.test.", screen.Markup));
        Assert.Equal("dave@example.test", screen.Find("[aria-label='Email address of the new member']").GetAttribute("value"));
    }

    [Fact]
    public void After_a_refused_member_the_dialog_can_be_used_and_closed_again()
    {
        var release = Server.HoldsRefusal(Sample.Call("POST", "members"), HttpStatusCode.Conflict, "unknown_email", "No user has the email address dave@example.test.");
        var screen = Open();
        screen.Button("Members").Click();
        AddMember(screen, "dave@example.test");
        Assert.True(screen.Button("Close").IsDisabled());

        // Answered later, as a real server does.
        release.SetResult();

        screen.WaitForAssertion(() => Assert.Contains("No user has the email address dave@example.test.", screen.Markup));
        screen.WaitForAssertion(() => Assert.False(screen.Button("Close").IsDisabled()), TimeSpan.FromSeconds(3));
        Assert.False(screen.Button("Remove Bob Lind").IsDisabled());
        Assert.False(screen.Has("[data-busy]"));
    }

    [Fact]
    public void The_owner_removes_a_member_after_being_asked()
    {
        var call = Sample.Call("DELETE", $"members/{Sample.Bob.Id}");
        Server.Done(call);
        var screen = Open();
        screen.Button("Members").Click();
        Assert.False(screen.Has("[title='Remove Alice Berg']"));

        screen.Button("Remove Bob Lind").Click();
        Assert.Contains("unassigned from all cards", screen.Markup);
        Assert.DoesNotContain(call, Server.Calls);
        screen.Button("Remove member").Click();

        screen.WaitForAssertion(() => Assert.Contains(call, Server.Calls));
    }

    [Fact]
    public void A_failed_removal_is_reported_inside_the_members_dialog_and_can_be_tried_again()
    {
        var call = Sample.Call("DELETE", $"members/{Sample.Bob.Id}");
        Server.Unreachable(call);
        var screen = Open();
        screen.Button("Members").Click();
        screen.Button("Remove Bob Lind").Click();
        screen.Button("Remove member").Click();

        // Behind the open dialog the message could not be reached.
        screen.WaitForAssertion(() => Assert.Contains("The server cannot be reached.", screen.Find(".members").ParentElement!.TextContent));
        Assert.Single(screen.FindAll("[role='alert']"));
        Server.Done(call);
        screen.Button("Try again").Click();

        screen.WaitForAssertion(() => Assert.False(screen.Has("[role='alert']")));
        Assert.Equal(2, Server.Calls.Count(c => c == call));
    }

    [Fact]
    public void Deleting_the_board_asks_first_and_returns_to_the_overview()
    {
        var call = $"DELETE /api/boards/{Sample.Id}";
        Server.Done(call);
        var screen = Open();

        screen.Button("Delete board").Click();
        screen.Button("Cancel").Click();
        Assert.DoesNotContain(call, Server.Calls);

        screen.Button("Delete board").Click();
        screen.FindAll("fluent-button").Last(b => b.TextContent.Trim() == "Delete board").Click();

        screen.WaitForAssertion(() => Assert.Equal("/", Path));
        Assert.Contains(call, Server.Calls);
    }

    [Fact]
    public void Archived_cards_show_title_and_list_without_the_card_test_id_and_can_be_restored()
    {
        var archived = new ArchivedCardDto(Guid.NewGuid(), "Old idea", "Backlog");
        var archive = Sample.Call("GET", "archive");
        var restore = Sample.Call("POST", $"cards/{archived.Id}/restore");
        Server.Answers(archive, new[] { archived });
        Server.Done(restore);
        var screen = Open();

        screen.Button("Archived cards").Click();

        screen.WaitForAssertion(() => Assert.Contains("Old idea", screen.Find(".archive li").TextContent));
        Assert.Contains("Backlog", screen.Find(".archive li").TextContent);
        Assert.False(screen.Has(".archive [data-testid='card']"));
        Server.Answers(archive, Array.Empty<ArchivedCardDto>());

        screen.Button("Restore Old idea").Click();

        screen.WaitForAssertion(() => Assert.Contains("No archived cards.", screen.Markup));
        Assert.Contains(restore, Server.Calls);
    }

    [Fact]
    public void Restoring_on_a_board_without_lists_says_to_add_one_first()
    {
        var archived = new ArchivedCardDto(Guid.NewGuid(), "Old idea", "Backlog");
        Server.Answers(Sample.Call("GET", "archive"), new[] { archived });
        Server.Refuses(Sample.Call("POST", $"cards/{archived.Id}/restore"), HttpStatusCode.Conflict, "no_lists", "Add a list first, then restore the card.");
        var screen = Open();
        screen.Button("Archived cards").Click();
        screen.WaitForAssertion(() => Assert.True(screen.Has(".archive li")));

        screen.Button("Restore Old idea").Click();

        screen.WaitForAssertion(() => Assert.Contains("Add a list first, then restore the card.", screen.Markup));
    }

    [Fact]
    public void An_archive_that_fails_to_load_can_be_loaded_again()
    {
        var archive = Sample.Call("GET", "archive");
        Server.Unreachable(archive);
        var screen = Open();
        screen.Button("Archived cards").Click();
        screen.WaitForAssertion(() => Assert.Contains("The server cannot be reached.", screen.Markup));
        Assert.DoesNotContain("No archived cards.", screen.Markup);
        Server.Answers(archive, Array.Empty<ArchivedCardDto>());

        screen.Button("Try again").Click();

        screen.WaitForAssertion(() => Assert.Contains("No archived cards.", screen.Markup));
    }
}
