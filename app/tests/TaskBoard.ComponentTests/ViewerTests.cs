using System.Net;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Client.Pages;
using TaskBoard.Shared;

namespace TaskBoard.ComponentTests;

public sealed class ViewerTests : CommentTest
{
    private static BoardDto Viewing => Sample.Default() with { Role = BoardRole.Viewer };

    private const string ViewerReason = "You are a viewer of this board";

    private static void Absent(IRenderedComponent<BoardPage> screen, params string[] selectors)
    {
        foreach (var selector in selectors)
        {
            Assert.True(screen.FindAll(selector).Count == 0, $"A viewer sees {selector}.");
        }
    }

    [Fact]
    public void A_viewer_sees_the_board_and_no_control_that_changes_it()
    {
        var screen = Open(Viewing);

        Assert.Equal(["Write the redirect map", "Collect customer quotes"], Titles(screen, "Backlog"));
        Absent(screen, Id("list-add"), Id("card-add"), ".list-menu", ".delete-board", "[draggable=true]", "form");
    }

    [Fact]
    public void A_viewer_filters_the_cards()
    {
        var screen = Open(Viewing);

        screen.Type(Id("filter-text"), "redirect");

        Assert.Equal(["Write the redirect map"], Titles(screen, "Backlog"));
    }

    [Fact]
    public void A_viewers_card_dialog_only_shows()
    {
        var screen = OpenCard(With(Question), Viewing);

        Assert.True(screen.Find(Id("card-dialog-title")).HasAttribute("readonly"));
        Assert.True(screen.Find(Id("card-dialog-description")).HasAttribute("readonly"));
        Assert.True(screen.Find(Id("card-dialog-list")).IsOff());
        Assert.All(screen.FindAll(".checklist fluent-checkbox"), box => Assert.True(box.IsOff()));
        Assert.Single(Comments(screen));
        Absent(screen,
            Id("card-dialog-save"), Id("card-dialog-remove"), ".restore", ".add-item", ".rename-item", ".remove-item",
            ".add-label", ".assign", Id("comment-input"), Id("comment-submit"), ".delete-comment");
        screen.Find($"{Id("card-dialog")} .cancel").Click();
        screen.WaitForAssertion(() => Assert.False(IsOpen(screen)));
    }

    [Fact]
    public void A_viewer_reads_the_archive_without_restoring()
    {
        var old = Sample.Card("Old idea");
        Server.Get($"{Sample.Url}/archive", new[] { new ArchivedCardDto(old.Id, "Old idea", "Backlog") });
        Server.Get($"{Sample.Url}/cards/{old.Id}",
            new CardDetailDto(old.Id, "Old idea", "", null, Sample.Backlog, [], [], [], 3, true));
        var screen = Open(Viewing);

        screen.Find(".open-archive").Click();
        screen.WaitForElement(".open-archived");
        Absent(screen, ".restore");
        screen.Find(".open-archived").Click();

        screen.WaitForElement(Id("card-dialog-title"));
        Absent(screen, ".restore", Id("card-dialog-save"));
    }

    [Fact]
    public void Someone_made_a_viewer_keeps_the_typed_card_title_on_screen_and_cannot_save_it()
    {
        var screen = Open();
        var add = List(screen, "Backlog").QuerySelector(Id("card-add"))!;
        add.Click();
        screen.Type(Id("card-title-input"), "Half a thought");
        Server.Refuse($"POST {Sample.Url}/lists/{Sample.Backlog}/cards", HttpStatusCode.Forbidden,
            ErrorCodes.Viewer, "You are a viewer of this board, so you cannot change it.");
        ServerHas(Viewing);

        screen.Find("form.name-form").Submit();

        screen.WaitForAssertion(() => Assert.True(screen.Find(Id("card-title-input")).HasAttribute("readonly")));
        Assert.Equal("Half a thought", screen.Find(Id("card-title-input")).GetAttribute("value"));
        Assert.Contains(ViewerReason, screen.Find("form.name-form").Text());
        Absent(screen, Id("card-add-submit"));
        screen.Find("form.name-form .cancel").Click();
        screen.WaitForAssertion(() => Absent(screen, "form.name-form", Id("card-add")));
    }

    [Fact]
    public void Someone_made_a_viewer_keeps_everything_typed_in_the_card_dialog_and_cannot_save_it()
    {
        var screen = OpenCard();
        screen.Type(Id("card-dialog-title"), "My title");
        screen.Find(".add-item").Click();
        screen.Type(".new-item fluent-text-input", "My item");
        screen.Find(".add-label").Click();
        screen.Type(".new-label fluent-text-input", "My label");
        TypeComment(screen, "My comment");
        Server.Refuse("POST " + CommentsUrl, HttpStatusCode.Forbidden,
            ErrorCodes.Viewer, "You are a viewer of this board, so you cannot change it.");
        ServerHas(Viewing);

        Post(screen);

        screen.WaitForAssertion(() => Absent(screen, Id("card-dialog-save"), Id("comment-submit")));
        Assert.Contains(ViewerReason, screen.Find(Id("card-dialog")).Text());
        Assert.Equal("My title", Value(screen, "card-dialog-title"));
        Assert.Equal("My comment", CommentText(screen));
        foreach (var field in new[] { ".new-item fluent-text-input", ".new-label fluent-text-input", Id("comment-input") })
        {
            Assert.True(screen.Find(field).HasAttribute("readonly"), field);
        }

        Assert.Equal("My item", screen.Find(".new-item fluent-text-input").GetAttribute("value"));
        Assert.Equal("My label", screen.Find(".new-label fluent-text-input").GetAttribute("value"));
        Absent(screen, ".new-item fluent-button", ".new-label fluent-button");
    }

    [Fact]
    public void The_members_dialog_shows_everyones_role_to_a_viewer()
    {
        var vera = new MemberDto(Guid.NewGuid(), "Vera Vik", "vera@example.test", 2, BoardRole.Viewer);
        var screen = Open(Viewing with { Members = [Sample.Alice, Sample.Bob, vera] });

        screen.Find(".open-members").Click();

        Assert.Equal(["Owner", "Editor", "Viewer"], screen.FindAll(".member-list .role").Select(r => r.Text()));
        Absent(screen, ".member-list fluent-dropdown", ".remove-member", "form.add-member");
    }

    [Fact]
    public async Task The_owner_chooses_the_role_when_adding_and_the_choice_starts_on_Editor()
    {
        var screen = Open();
        screen.Find(".open-members").Click();
        Server.On($"POST {Sample.Url}/members");
        FluentSelect<BoardRole, BoardRole> Choice() => screen.FindComponents<FluentSelect<BoardRole, BoardRole>>()
            .Single(s => s.Instance.Label == "Role").Instance;
        Assert.Equal(BoardRole.Editor, Choice().Value);

        await screen.InvokeAsync(() => Choice().ValueChanged.InvokeAsync(BoardRole.Viewer));
        screen.Type("form.add-member fluent-text-input", "carol@example.test");
        screen.Find("form.add-member").Submit();

        screen.WaitForAssertion(() => Assert.Equal(BoardRole.Editor, Choice().Value));
        Assert.Equal((int)BoardRole.Viewer, Server.BodyOf($"POST {Sample.Url}/members").GetProperty("role").GetInt32());
    }

    [Fact]
    public async Task The_owner_changes_a_role_but_not_their_own()
    {
        var module = JSInterop.SetupModule("./js/page.js");
        module.Mode = JSRuntimeMode.Loose;
        var screen = Open();
        screen.Find(".open-members").Click();
        var url = $"PUT {Sample.Url}/members/{Sample.Bob.Id}/role";
        Server.On(url);
        ServerHas(Sample.Default() with { Members = [Sample.Alice, Sample.Bob with { Role = BoardRole.Viewer }] });
        var role = Assert.Single(screen.FindComponents<FluentSelect<BoardRole, BoardRole>>(),
            s => s.Instance.AriaLabel == "Role of Bob Lind").Instance;
        Assert.Equal(["Owner"], screen.FindAll(".member-list .role").Select(r => r.Text()));

        await screen.InvokeAsync(() => role.ValueChanged.InvokeAsync(BoardRole.Viewer));

        screen.WaitForAssertion(() => Assert.Equal(
            BoardRole.Viewer,
            screen.FindComponents<FluentSelect<BoardRole, BoardRole>>()
                .Single(s => s.Instance.AriaLabel == "Role of Bob Lind").Instance.Value));
        Assert.Equal((int)BoardRole.Viewer, Server.BodyOf(url).GetProperty("role").GetInt32());

        // The field was off during the change. The control inside it takes the focus back.
        screen.WaitForAssertion(() => Assert.Equal(
            $"[data-member='{Sample.Bob.Id}']", module.VerifyInvoke("focusControl").Arguments[0]));
    }

    [Fact]
    public async Task A_role_that_was_not_stored_says_why_and_shows_the_role_as_it_is()
    {
        var screen = Open();
        screen.Find(".open-members").Click();
        Server.Break($"PUT {Sample.Url}/members/{Sample.Bob.Id}/role");
        FluentSelect<BoardRole, BoardRole> Role() => screen.FindComponents<FluentSelect<BoardRole, BoardRole>>()
            .Single(s => s.Instance.AriaLabel == "Role of Bob Lind").Instance;
        var first = Role();

        await screen.InvokeAsync(() => first.ValueChanged.InvokeAsync(BoardRole.Viewer));

        screen.WaitForAssertion(() => Assert.Contains("did not answer", screen.Find(".members-dialog [role=alert]").Text()));
        Assert.Equal(BoardRole.Editor, Role().Value);
        Assert.NotSame(first, Role());
    }
}
