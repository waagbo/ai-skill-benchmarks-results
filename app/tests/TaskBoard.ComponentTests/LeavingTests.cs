using System.Net;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Client;
using TaskBoard.Client.Api;
using TaskBoard.Client.Layout;
using TaskBoard.Client.Pages;
using TaskBoard.Shared;

namespace TaskBoard.ComponentTests;

/// <summary>Leaving a page, by choice or because the session ended.</summary>
public sealed class LeavingTests : ClientTest
{
    private static readonly UserDto Alice = new(Guid.NewGuid(), "Alice Berg", "alice@example.test", 0);

    private NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    private IRenderedComponent<SignedInLayout> OverviewWithTypedName(string name)
    {
        Server.Get("api/auth/me", Alice);
        Server.Get("api/boards", Array.Empty<BoardSummaryDto>());
        var screen = Render<SignedInLayout>(p => p.Add<Overview>(l => l.Body));
        screen.Find(Id("board-create")).Click();
        screen.Find(Id("board-name-input")).Change(name);
        return screen;
    }

    [Theory]
    [InlineData(false, "http://localhost/")]
    [InlineData(true, "http://localhost/boards/1")]
    public void Leaving_with_typed_text_asks_first(bool leaveAnyway, string where)
    {
        var confirm = JSInterop.Setup<bool>("confirm", _ => true);
        confirm.SetResult(leaveAnyway);
        var screen = OverviewWithTypedName("Launch");
        Assert.True(screen.FindComponent<NavigationLock>().Instance.ConfirmExternalNavigation);

        Navigation.NavigateTo("boards/1");

        Assert.Single(confirm.Invocations);
        Assert.Equal(where, Navigation.Uri);
    }

    [Fact]
    public void Leaving_with_nothing_typed_does_not_ask()
    {
        var screen = OverviewWithTypedName("   ");

        Navigation.NavigateTo("boards/1");

        Assert.False(screen.FindComponent<NavigationLock>().Instance.ConfirmExternalNavigation);
        Assert.Equal("http://localhost/boards/1", Navigation.Uri);
        Assert.Empty(JSInterop.Invocations["confirm"]);
    }

    [Fact]
    public void A_session_that_ends_leads_to_sign_in_without_asking()
    {
        Navigation.NavigateTo("boards/1");
        OverviewWithTypedName("Launch");
        var session = Services.GetRequiredService<SessionState>();

        // Two requests can both find that the session is over.
        session.End();
        session.End();

        Assert.Equal("http://localhost/login?returnUrl=%2Fboards%2F1", Navigation.Uri);
        Assert.Empty(JSInterop.Invocations["confirm"]);
    }
}

/// <summary>A board that is gone is left at once: what was typed on it has nowhere to go.</summary>
public sealed class GoneBoardTests : ClientTest
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_deleted_board_is_left_without_asking_about_typed_text(bool deletedHere)
    {
        var stay = JSInterop.Setup<bool>("confirm", _ => true);
        stay.SetResult(false);
        Server.Get("api/auth/me", new UserDto(Sample.Alice.Id, "Alice Berg", "alice@example.test", 0));
        Server.Get(Sample.Url, Sample.Default());
        Services.GetRequiredService<NavigationManager>().NavigateTo($"boards/{Sample.BoardId}");
        var screen = Render<SignedInLayout>(layout => layout.Add<BoardPage>(
            l => l.Body, page => page.Add(b => b.BoardId, Sample.BoardId)));
        screen.Find(Id("card-add")).Click();
        screen.Find(Id("card-title-input")).Change("Half typed");

        if (deletedHere)
        {
            Server.On("DELETE " + Sample.Url);
            screen.Find(".delete-board").Click();
            screen.Find(".confirm-delete").Click();
        }
        else
        {
            Server.Refuse($"POST {Sample.Url}/lists/{Sample.Backlog}/cards", HttpStatusCode.NotFound,
                ErrorCodes.BoardNotFound, "This board does not exist or was deleted.");
            screen.Find(Id("card-title-input")).Closest("form")!.Submit();
        }

        screen.WaitForAssertion(() => Assert.Equal(
            "http://localhost/", Services.GetRequiredService<NavigationManager>().Uri));
        Assert.Empty(JSInterop.Invocations["confirm"]);
    }
}

public sealed class LeftBoardTests : BoardPageTest
{
    [Fact]
    public async Task A_late_answer_for_a_board_that_was_left_changes_nothing_elsewhere()
    {
        var screen = Open();
        var held = Server.Hold($"POST {Sample.Url}/lists/{Sample.Backlog}/cards");
        screen.Find(Id("card-add")).Click();
        screen.Find(Id("card-title-input")).Change("Sent");
        screen.Find(Id("card-title-input")).Closest("form")!.Submit();
        await DisposeComponentsAsync();
        var unsaved = Services.GetRequiredService<UnsavedInput>();
        unsaved.Set("a form on the page that is open now", true);
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("boards/other");

        held.Refuse(HttpStatusCode.NotFound, ErrorCodes.BoardNotFound, "This board does not exist or was deleted.");
        await Task.Delay(100, Xunit.TestContext.Current.CancellationToken);

        Assert.True(unsaved.Any);
        Assert.Equal("http://localhost/boards/other", navigation.Uri);
    }
}

public sealed class UnsavedCardTests : CardDialogTest
{
    [Fact]
    public void A_changed_card_counts_as_unsaved_until_it_is_saved_or_dropped()
    {
        var screen = OpenCard();
        var unsaved = Services.GetRequiredService<UnsavedInput>();
        Assert.False(unsaved.Any);

        screen.Type(Id("card-dialog-title"), "Changed");
        Assert.True(unsaved.Any);

        screen.Find($"{Id("card-dialog")} .cancel").Click();
        Assert.False(unsaved.Any);
    }
}

public sealed class TokenTests : ClientTest
{
    [Fact]
    public async Task A_stale_anti_forgery_token_is_replaced_and_the_change_sent_again()
    {
        var api = Services.GetRequiredService<ApiClient>();
        Server.On("POST api/boards");
        await api.SendAsync(HttpMethod.Post, "api/boards");
        var held = Server.Hold("POST api/boards");

        var sent = api.SendAsync(HttpMethod.Post, "api/boards");
        Server.On("POST api/boards");
        held.Refuse(HttpStatusCode.BadRequest, ErrorCodes.Antiforgery, "The page is out of date.");

        Assert.Null(await sent);
        Assert.Equal(3, Server.Count("POST api/boards"));
        Assert.Equal(2, Server.Count("GET api/auth/antiforgery"));
    }

    // The cookie is the browser's, not the tab's: another tab may have signed in as someone else.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_change_is_not_sent_for_a_user_other_than_the_one_on_screen(bool tokenIsFetchedAgain)
    {
        var api = Services.GetRequiredService<ApiClient>();
        var session = Services.GetRequiredService<SessionState>();
        var alice = new UserDto(Guid.NewGuid(), "Alice Berg", "alice@example.test", 0);
        session.User = alice;
        var ended = false;
        session.Ended += () => ended = true;
        Server.On("POST api/boards");
        if (tokenIsFetchedAgain)
        {
            Server.Get("api/auth/antiforgery", new AntiforgeryDto("token", alice.Id));
            await api.SendAsync(HttpMethod.Post, "api/boards");
            Server.Refuse("POST api/boards", HttpStatusCode.BadRequest, ErrorCodes.Antiforgery, "Out of date.");
        }

        var sentBefore = Server.Changes.Count;
        Server.Get("api/auth/antiforgery", new AntiforgeryDto("other token", Guid.NewGuid()));

        var error = await api.SendAsync(HttpMethod.Post, "api/boards");

        Assert.NotNull(error);
        Assert.True(ended);
        // With an old token the server is asked once, and refuses. It is not asked again.
        Assert.Equal(sentBefore + (tokenIsFetchedAgain ? 1 : 0), Server.Changes.Count);
    }

    // The first refusal ends the session, which must not let the second one through unchecked.
    [Fact]
    public async Task Changes_that_are_on_their_way_together_are_both_kept_from_the_other_user()
    {
        var api = Services.GetRequiredService<ApiClient>();
        var session = Services.GetRequiredService<SessionState>();
        var alice = new UserDto(Guid.NewGuid(), "Alice Berg", "alice@example.test", 0);
        session.User = alice;
        Server.Get("api/auth/antiforgery", new AntiforgeryDto("token", alice.Id));
        Server.On("POST api/boards");
        await api.SendAsync(HttpMethod.Post, "api/boards");
        Server.Get("api/auth/antiforgery", new AntiforgeryDto("other token", Guid.NewGuid()));
        var first = Server.Hold("POST api/boards");
        var sentFirst = api.SendAsync(HttpMethod.Post, "api/boards");
        var second = Server.Hold("POST api/boards");
        var sentSecond = api.SendAsync(HttpMethod.Post, "api/boards");
        Server.On("POST api/boards");

        first.Refuse(HttpStatusCode.BadRequest, ErrorCodes.Antiforgery, "Out of date.");
        await sentFirst;
        second.Refuse(HttpStatusCode.BadRequest, ErrorCodes.Antiforgery, "Out of date.");

        Assert.NotNull(await sentSecond);
        Assert.Equal(3, Server.Count("POST api/boards"));
    }

    [Fact]
    public async Task A_server_error_without_words_for_the_user_gets_some()
    {
        var api = Services.GetRequiredService<ApiClient>();
        Server.On("POST api/boards", HttpStatusCode.InternalServerError, new { detail = "stack trace" });

        var error = await api.SendAsync(HttpMethod.Post, "api/boards");

        Assert.Equal("The server could not do that. Try again.", error!.Message);
    }
}
