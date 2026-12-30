using System.Net;
using AngleSharp.Dom;
using Bunit;
using TaskBoard.Client.Pages;
using TaskBoard.Shared;

namespace TaskBoard.ComponentTests;

public class SignInScreenTests : ScreenTest
{
    private const string Login = "POST /api/auth/login";

    private IRenderedComponent<SignIn> Filled()
    {
        var screen = Render<SignIn>();
        screen.TestId("login-email").Change("alice@example.test");
        screen.TestId("login-password").Change("Passw0rd!");
        return screen;
    }

    [Fact]
    public void Signing_in_opens_the_overview()
    {
        Server.Answers(Login, new UserDto(Guid.NewGuid(), "Alice Berg", "alice@example.test"));
        var screen = Filled();

        screen.TestId("login-submit").Click();

        screen.WaitForAssertion(() => Assert.Equal("/", Path));
        Assert.Equal(new LoginRequest("alice@example.test", "Passw0rd!"), Server.Sent<LoginRequest>(Login));
    }

    [Fact]
    public void Enter_in_the_password_field_signs_in()
    {
        Server.Answers(Login, new UserDto(Guid.NewGuid(), "Alice Berg", "alice@example.test"));
        var screen = Filled();

        screen.TestId("login-password").KeyDown("Enter");

        screen.WaitForAssertion(() => Assert.Contains(Login, Server.Calls));
    }

    [Fact]
    public void A_refused_sign_in_shows_the_message_and_keeps_the_input()
    {
        Server.Refuses(Login, HttpStatusCode.Unauthorized, "sign_in_failed", "Sign-in failed. Check.");
        Navigation.NavigateTo("login");
        var screen = Filled();

        screen.TestId("login-submit").Click();

        screen.WaitForAssertion(() => Assert.Contains("Sign-in failed. Check.", screen.Markup));
        Assert.Equal("/login", Path);
        Assert.Equal("alice@example.test", screen.TestId("login-email").GetAttribute("value"));
    }

    [Fact]
    public void After_a_refusal_the_password_field_gets_the_focus_once_it_takes_it()
    {
        Server.Refuses(Login, HttpStatusCode.Unauthorized, "sign_in_failed", "Sign-in failed. Check.");
        var screen = Filled();

        screen.TestId("login-submit").Click();

        screen.WaitForAssertion(() => Assert.Single(JSInterop.Invocations["taskBoard.focusWhenReady"]), TimeSpan.FromSeconds(3));
    }

    [Fact]
    public void While_signing_in_the_form_is_locked()
    {
        var release = Server.Holds(Login, new UserDto(Guid.NewGuid(), "Alice Berg", "alice@example.test"));
        var screen = Filled();

        screen.TestId("login-submit").Click();
        screen.TestId("login-submit").Click();

        Assert.True(screen.TestId("login-submit").IsDisabled());
        Assert.True(screen.TestId("login-email").IsDisabled());
        Assert.True(screen.TestId("login-password").IsDisabled());
        Assert.Single(Server.Calls, Login);
        release.SetResult();
    }

    [Fact]
    public void An_unreachable_server_offers_to_try_again()
    {
        Server.Unreachable(Login);
        var screen = Filled();
        screen.TestId("login-submit").Click();
        screen.WaitForAssertion(() => Assert.Contains("The server cannot be reached.", screen.Markup));
        Server.Answers(Login, new UserDto(Guid.NewGuid(), "Alice Berg", "alice@example.test"));

        screen.Button("Try again").Click();

        screen.WaitForAssertion(() => Assert.Equal(2, Server.Calls.Count()));
        Assert.Equal("alice@example.test", Server.Sent<LoginRequest>(Login).Email);
    }

    [Fact]
    public void The_fields_accept_no_more_than_the_limits()
    {
        var screen = Render<SignIn>();

        Assert.Equal("254", screen.TestId("login-email").GetAttribute("maxlength"));
        Assert.Equal("128", screen.TestId("login-password").GetAttribute("maxlength"));
    }
}
