using System.Net;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Client;
using TaskBoard.Client.Layout;
using TaskBoard.Client.Pages;
using TaskBoard.Shared;

namespace TaskBoard.ComponentTests;

public sealed class SessionRenewalTests : ClientTest
{
    private const string Renew = "POST api/auth/renew";

    private static readonly UserDto Alice = new(Sample.Alice.Id, "Alice Berg", "alice@example.test", 0);

    private PageEvents Page => Services.GetRequiredService<PageEvents>();

    private IRenderedComponent<SignedInLayout> SignedIn()
    {
        Server.Get("api/auth/me", Alice);
        Server.Get("api/boards", Array.Empty<BoardSummaryDto>());
        Server.On(Renew);
        return Render<SignedInLayout>(p => p.Add<Overview>(l => l.Body));
    }

    private int IdleSeconds() => Server.BodyOf(Renew).GetProperty("idleSeconds").GetInt32();

    private void Sent(IRenderedComponent<SignedInLayout> screen, int times) =>
        Assert.True(SpinWait.SpinUntil(() => Server.Count(Renew) == times, 2000), $"{Server.Count(Renew)} renewals");

    [Fact]
    public void The_signed_in_screen_listens_for_typing_and_clicking()
    {
        var module = JSInterop.SetupModule("./js/page.js");
        module.Mode = JSRuntimeMode.Loose;

        SignedIn();

        module.VerifyInvoke("listen");
    }

    [Fact]
    public async Task Typing_and_clicking_renew_the_session_at_most_once_a_minute()
    {
        var screen = SignedIn();
        Time.Advance(TimeSpan.FromMinutes(5));
        Assert.Equal(0, Server.Count(Renew));

        await screen.InvokeAsync(Page.Typed);
        Sent(screen, 1);
        Assert.Equal(0, IdleSeconds());
        Assert.True(Server.HeadersOf(Renew).ContainsKey(ApiHeaders.Automatic));
        Time.Advance(TimeSpan.FromSeconds(10));
        await screen.InvokeAsync(Page.Typed);
        Time.Advance(TimeSpan.FromSeconds(10));
        await screen.InvokeAsync(Page.Pressed);
        Time.Advance(TimeSpan.FromSeconds(39));
        Assert.Equal(1, Server.Count(Renew));
        await screen.InvokeAsync(() => Time.Advance(TimeSpan.FromSeconds(1)));

        // What was done inside the minute is told when it is over, with how long ago it was.
        Sent(screen, 2);
        Assert.Equal(40, IdleSeconds());
        await screen.InvokeAsync(() => Time.Advance(TimeSpan.FromMinutes(5)));
        Assert.Equal(2, Server.Count(Renew));
    }

    [Fact]
    public async Task A_renewal_that_finds_the_session_over_leads_to_sign_in()
    {
        var screen = SignedIn();
        Server.On(Renew, HttpStatusCode.Unauthorized);

        await screen.InvokeAsync(Page.Typed);

        var navigation = Services.GetRequiredService<NavigationManager>();
        screen.WaitForAssertion(() => Assert.Equal("http://localhost/login", navigation.Uri));
    }

    [Fact]
    public void An_open_board_whose_session_has_ended_goes_to_sign_in_at_the_next_check()
    {
        Server.Get("api/auth/me", Alice);
        Server.Get(Sample.Url, Sample.Default());
        Server.On($"GET {Sample.Url}/revision", HttpStatusCode.Unauthorized);
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo($"boards/{Sample.BoardId}");
        var screen = Render<SignedInLayout>(p => p.Add(l => l.Body, (RenderFragment)(body =>
        {
            body.OpenComponent<BoardPage>(0);
            body.AddAttribute(1, nameof(BoardPage.BoardId), Sample.BoardId);
            body.CloseComponent();
        })));
        screen.WaitForElement(Id("board-title"));

        Time.Advance(TimeSpan.FromSeconds(2));

        screen.WaitForAssertion(() =>
            Assert.Equal($"http://localhost/login?returnUrl=%2Fboards%2F{Sample.BoardId}", navigation.Uri));
    }
}
