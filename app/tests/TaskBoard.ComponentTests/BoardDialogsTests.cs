using System.Net;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Client.Pages;
using TaskBoard.Shared;

namespace TaskBoard.ComponentTests;

public sealed class MembersDialogTests : BoardPageTest
{
    private static readonly string Members = $"{Sample.Url}/members";

    private IRenderedComponent<BoardPage> OpenMembers(BoardDto? board = null)
    {
        var screen = Open(board);
        screen.Find(".open-members").Click();
        return screen;
    }

    private static IEnumerable<string> Names(IRenderedComponent<BoardPage> screen) =>
        screen.FindAll(".member-list .name").Select(n => n.Text());

    private static string Alert(IRenderedComponent<BoardPage> screen) =>
        screen.Find(".members-dialog [role=alert]").Text();

    [Fact]
    public void Everyone_on_the_board_is_listed_and_the_owner_is_marked()
    {
        var screen = OpenMembers();

        Assert.Equal(["Alice Berg", "Bob Lind"], Names(screen));
        Assert.Single(screen.FindAll(".member-list .owner"));
    }

    [Fact]
    public void A_member_who_is_not_the_owner_only_reads_the_list()
    {
        var screen = OpenMembers(Sample.Default() with { Role = BoardRole.Editor });

        Assert.Equal(["Alice Berg", "Bob Lind"], Names(screen));
        Assert.Empty(screen.FindAll(".remove-member"));
        Assert.Empty(screen.FindAll("form.add-member"));
        Assert.Empty(screen.FindAll(".delete-board"));
    }

    [Fact]
    public void The_owner_adds_a_member_by_email()
    {
        var screen = OpenMembers();
        Server.On("POST " + Members);
        screen.Type("form.add-member fluent-text-input", " carol@example.test ");
        var carol = new MemberDto(Guid.NewGuid(), "Carol Dahl", "carol@example.test", 2, BoardRole.Editor);
        ServerHas(Sample.Default() with { Members = [Sample.Alice, Sample.Bob, carol] });
        var before = FocusMoves;

        screen.Find("form.add-member").Submit();

        screen.WaitForAssertion(() => Assert.Equal(["Alice Berg", "Bob Lind", "Carol Dahl"], Names(screen)));
        Assert.Equal("carol@example.test", Server.BodyOf("POST " + Members).GetProperty("email").GetString());
        Assert.Equal("", screen.Find("form.add-member fluent-text-input").GetAttribute("value") ?? "");
        // Ready for the next address.
        screen.WaitForAssertion(() => AssertFocusMovedTo(screen.Field("form.add-member fluent-text-input").Element, before));
    }

    [Theory]
    [InlineData(ErrorCodes.UnknownUser, "No user has this email address.")]
    [InlineData(ErrorCodes.AlreadyMember, "This person is already on the board.")]
    public void A_refused_address_says_why_and_stays_typed(string code, string message)
    {
        var screen = OpenMembers();
        Server.Refuse("POST " + Members, HttpStatusCode.Conflict, code, message);
        screen.Type("form.add-member fluent-text-input", "who@example.test");

        screen.Find("form.add-member").Submit();

        screen.WaitForAssertion(() => Assert.Contains(message, Alert(screen)));
        Assert.Equal("who@example.test", screen.Find("form.add-member fluent-text-input").GetAttribute("value"));
    }

    [Fact]
    public async Task While_a_member_is_removed_the_dialog_cannot_be_closed()
    {
        var screen = OpenMembers();
        Server.Hold($"DELETE {Members}/{Sample.Bob.Id}");
        screen.Find(".remove-member").Click();

        await EscapeAsync(screen);

        Assert.Single(screen.FindAll(".members-dialog"));
    }

    [Fact]
    public void While_a_member_is_added_the_dialog_cannot_be_closed()
    {
        var screen = OpenMembers();
        Server.Hold("POST " + Members);
        screen.Type("form.add-member fluent-text-input", "carol@example.test");

        screen.Find("form.add-member").Submit();

        Assert.All(screen.FindAll(".members-dialog fluent-button"), button => Assert.True(button.IsOff()));
        Assert.True(screen.Find("form.add-member fluent-text-input").IsOff());
    }

    [Fact]
    public void The_owner_removes_a_member_but_not_themselves()
    {
        var screen = OpenMembers();
        var request = $"DELETE {Members}/{Sample.Bob.Id}";
        Server.On(request);
        ServerHas(Sample.Default() with { Members = [Sample.Alice] });
        Assert.Single(screen.FindAll(".remove-member"));

        screen.Find("[aria-label='Remove Bob Lind']").Click();

        screen.WaitForAssertion(() => Assert.Equal(["Alice Berg"], Names(screen)));
        Assert.Equal([request], Server.Changes);
    }
}

public sealed class ArchiveDialogTests : BoardPageTest
{
    private static readonly string Archive = $"{Sample.Url}/archive";
    private static readonly ArchivedCardDto Old = new(Guid.NewGuid(), "Old idea", "Backlog");

    private IRenderedComponent<BoardPage> OpenArchive()
    {
        var screen = Open();
        screen.Find(".open-archive").Click();
        return screen;
    }

    [Fact]
    public void It_loads_and_says_when_it_is_empty()
    {
        var held = Server.Hold("GET " + Archive);
        var screen = OpenArchive();
        Assert.Contains("Loading", screen.Find(".archive-dialog [role=status]").Text());

        held.Answer(HttpStatusCode.OK, Array.Empty<ArchivedCardDto>());

        screen.WaitForAssertion(() => Assert.Contains("archive is empty", screen.Find(".archive-dialog").Text()));
    }

    [Fact]
    public void Archived_cards_show_their_title_and_former_list()
    {
        Server.Get(Archive, new[] { Old });

        var screen = OpenArchive();

        Assert.Equal("Old idea", screen.Find(".archive-dialog .open-archived").Text());
        Assert.Contains("Backlog", screen.Find(".archive-dialog .former-list").Text());
    }

    [Fact]
    public void A_card_is_restored_from_the_list()
    {
        Server.Get(Archive, new[] { Old });
        var screen = OpenArchive();
        var request = $"POST {Sample.Url}/cards/{Old.Id}/restore";
        Server.On(request);
        Server.Get(Archive, Array.Empty<ArchivedCardDto>());

        screen.Find("[aria-label='Restore Old idea']").Click();

        screen.WaitForAssertion(() => Assert.Contains("archive is empty", screen.Find(".archive-dialog").Text()));
        Assert.Equal([request], Server.Changes);
    }

    [Fact]
    public void An_archived_card_opens_read_only_and_can_be_restored_there()
    {
        Server.Get(Archive, new[] { Old });
        Server.Get($"{Sample.Url}/cards/{Old.Id}",
            new CardDetailDto(Old.Id, "Old idea", "", null, Sample.Backlog, [], [], [], 3, true));
        Server.On($"POST {Sample.Url}/cards/{Old.Id}/restore");
        var screen = OpenArchive();

        screen.Find(".open-archived").Click();
        screen.WaitForElement(Id("card-dialog-title"));
        Assert.Empty(screen.FindAll(".archive-dialog"));
        Assert.True(screen.Find(Id("card-dialog-title")).HasAttribute("readonly"));
        screen.Find($"{Id("card-dialog")} .restore").Click();

        screen.WaitForAssertion(() => Assert.Empty(screen.FindAll(Id("card-dialog"))));
        Assert.Equal([$"POST {Sample.Url}/cards/{Old.Id}/restore"], Server.Changes);
    }

    [Fact]
    public void A_load_that_fails_can_be_tried_again()
    {
        Server.Break("GET " + Archive);
        var screen = OpenArchive();
        screen.WaitForAssertion(() =>
            Assert.Contains("did not answer", screen.Find(".archive-dialog [role=alert]").Text()));

        Server.Get(Archive, new[] { Old });
        screen.Find(".archive-dialog .retry").Click();

        screen.WaitForElement(".open-archived");
    }

    [Fact]
    public async Task While_a_card_is_restored_the_archive_stays_open()
    {
        var card = new ArchivedCardDto(Guid.NewGuid(), "Old plan", "Backlog");
        Server.Get($"{Sample.Url}/archive", new[] { card });
        Server.Hold($"POST {Sample.Url}/cards/{card.Id}/restore");
        var screen = Open();
        screen.Find(".open-archive").Click();
        screen.WaitForElement(".restore").Click();

        await EscapeAsync(screen);

        Assert.Single(screen.FindAll(".archive-dialog"));
        Assert.True(screen.Find(".archive-dialog .cancel").IsOff());
        Assert.True(screen.Find(".open-archived").IsOff());
    }
}

public sealed class DeleteBoardScreenTests : BoardPageTest
{
    private IRenderedComponent<BoardPage> Ask()
    {
        var screen = Open();
        screen.Find(".delete-board").Click();
        return screen;
    }

    [Fact]
    public void Deleting_asks_first()
    {
        var screen = Ask();

        Assert.Contains("Website relaunch", screen.Find(".delete-dialog").Text());
        Assert.Empty(Server.Changes);
        screen.Find(".delete-dialog .cancel").Click();
        Assert.Empty(screen.FindAll(".delete-dialog"));
        Assert.Empty(Server.Changes);
    }

    [Fact]
    public void Confirming_deletes_and_returns_to_the_overview()
    {
        var screen = Ask();
        Server.On("DELETE " + Sample.Url);
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo($"boards/{Sample.BoardId}");

        screen.Find(".delete-dialog .confirm-delete").Click();

        screen.WaitForAssertion(() => Assert.Equal("http://localhost/", navigation.Uri));
        Assert.Equal(["DELETE " + Sample.Url], Server.Changes);
    }

    [Fact]
    public void A_delete_that_fails_says_so_and_can_be_tried_again()
    {
        var screen = Ask();
        Server.Break("DELETE " + Sample.Url);

        screen.Find(".delete-dialog .confirm-delete").Click();

        screen.WaitForAssertion(() =>
            Assert.Contains("did not answer", screen.Find(".delete-dialog [role=alert]").Text()));
        Assert.False(screen.Find(".delete-dialog .confirm-delete").IsOff());
    }
}
