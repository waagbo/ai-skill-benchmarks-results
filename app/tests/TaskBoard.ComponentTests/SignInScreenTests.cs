using System.Net;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Client.Api;
using TaskBoard.Client.Pages;
using TaskBoard.Shared;

namespace TaskBoard.ComponentTests;

public sealed class SignInScreenTests : ClientTest
{
    private static readonly UserDto Alice = new(Guid.NewGuid(), "Alice Berg", "alice@example.test", 0);

    private IRenderedComponent<Login> Fill()
    {
        var screen = Render<Login>();
        screen.Type(Id("login-email"), "alice@example.test");
        screen.Type(Id("login-password"), "Passw0rd!");
        return screen;
    }

    [Fact]
    public void Signing_in_sends_email_and_password_and_opens_the_overview()
    {
        Server.On("POST api/auth/login", HttpStatusCode.OK, Alice);
        var screen = Fill();

        screen.Find("form").Submit();

        screen.WaitForAssertion(() =>
            Assert.Equal("http://localhost/", Services.GetRequiredService<NavigationManager>().Uri));
        var body = Server.BodyOf("POST api/auth/login");
        Assert.Equal("alice@example.test", body.GetProperty("email").GetString());
        Assert.Equal("Passw0rd!", body.GetProperty("password").GetString());
    }

    // Back can lead here while the client still shows someone, after another tab signed in as someone else.
    [Fact]
    public void Signing_in_is_not_held_back_by_whom_the_client_still_shows()
    {
        Services.GetRequiredService<SessionState>().User = Alice;
        Server.Get("api/auth/antiforgery", new AntiforgeryDto("token", Guid.NewGuid()));
        Server.On("POST api/auth/login", HttpStatusCode.OK, Alice);
        var screen = Fill();

        screen.Find("form").Submit();

        screen.WaitForAssertion(() => Assert.Equal(["POST api/auth/login"], Server.Changes));
    }

    [Fact]
    public void A_refused_sign_in_shows_why_and_keeps_the_email()
    {
        Server.Refuse("POST api/auth/login", HttpStatusCode.Unauthorized, ErrorCodes.InvalidLogin,
            "The email or password is wrong.");
        var screen = Fill();

        screen.Find("form").Submit();

        screen.WaitForAssertion(() =>
            Assert.Contains("The email or password is wrong.", screen.Find("[role=alert]").Text()));
        Assert.Equal("alice@example.test", screen.Find(Id("login-email")).GetAttribute("value"));
    }

    [Fact]
    public void A_refused_sign_in_gives_the_focus_back_to_the_email()
    {
        Server.Refuse("POST api/auth/login", HttpStatusCode.Unauthorized, ErrorCodes.InvalidLogin,
            "The email or password is wrong.");
        var screen = Fill();
        var before = FocusMoves;
        var field = screen.Find(Id("login-email")).Id;

        screen.Find("form").Submit();

        screen.WaitForAssertion(() => AssertFocusMovedTo(screen.Field(Id("login-email")).Element, before));
        // In the browser a field that was just off takes no focus yet, so it has to be a new one.
        Assert.NotEqual(field, screen.Find(Id("login-email")).Id);
        Assert.Equal("alice@example.test", screen.Find(Id("login-email")).GetAttribute("value"));
    }

    [Fact]
    public void While_signing_in_the_form_takes_no_input()
    {
        var held = Server.Hold("POST api/auth/login");
        var screen = Fill();

        screen.Find("form").Submit();

        Assert.True(screen.Find(Id("login-email")).IsOff());
        Assert.True(screen.Find(Id("login-password")).IsOff());
        Assert.True(screen.Find(Id("login-submit")).IsOff());
        held.Fail();
        screen.WaitForAssertion(() => Assert.False(screen.Find(Id("login-submit")).IsOff()));
        Assert.Contains("did not answer", screen.Find("[role=alert]").Text());
    }
}
