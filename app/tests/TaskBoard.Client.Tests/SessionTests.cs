using System.Net;
using Bunit;
using TaskBoard.Shared;

namespace TaskBoard.Client.Tests;

public class SessionTests : ClientTest
{
    private void SignedOut() => Api.Refuse("GET /api/session", HttpStatusCode.Unauthorized);

    [Theory]
    [InlineData("")]
    [InlineData("boards/8c4e2b7e-0000-0000-0000-000000000000")]
    [InlineData("nowhere")]
    public void Without_signing_in_only_the_sign_in_page_is_available(string path)
    {
        SignedOut();

        var app = Open(path);

        app.WaitForElement(TestId("login-submit"));
        Assert.Equal("login", Path);
        Assert.False(Has(app, "logout"));
    }

    [Fact]
    public void Signing_in_opens_the_overview()
    {
        SignedOut();
        Api.On("POST /api/session", Alice);
        Api.On("GET /api/boards", new List<BoardSummaryDto>());
        var app = Open();

        Type(app, "login-email", "alice@example.test");
        Type(app, "login-password", "Passw0rd!");
        Submit(app, "login-submit");

        app.WaitForElement(TestId("logout"));
        Assert.Equal("", Path);
        Assert.Equal(new SignInRequest("alice@example.test", "Passw0rd!"), Assert.Single(Api.Sent<SignInRequest>("POST /api/session")));
    }

    [Fact]
    public void While_signing_in_the_button_is_off_and_a_second_submit_sends_nothing()
    {
        SignedOut();
        Api.Hold("POST /api/session");
        var app = Open();
        Type(app, "login-email", "alice@example.test");

        Submit(app, "login-submit");
        Submit(app, "login-submit");

        app.WaitForAssertion(() => Assert.True(Element(app, "login-submit").HasAttribute("disabled")));
        Assert.True(Element(app, "login-email").HasAttribute("readonly"));
        Assert.Equal(1, Api.Count("POST /api/session"));
    }

    [Fact]
    public void A_refused_sign_in_shows_why_and_keeps_the_email()
    {
        SignedOut();
        Api.Refuse("POST /api/session", HttpStatusCode.Unauthorized, "Sign-in failed. The account may be locked.");
        var app = Open();
        Type(app, "login-email", "alice@example.test");

        Submit(app, "login-submit");

        SeesText(app, "The account may be locked.");
        Assert.Equal("alice@example.test", Value(Element(app, "login-email")));
        Assert.Equal("login", Path);
        Assert.False(Element(app, "login-submit").HasAttribute("disabled"));
    }

    [Fact]
    public void A_request_without_an_answer_after_30_seconds_counts_as_failed()
    {
        SignedOut();
        Api.Hold("POST /api/session");
        var app = Open();
        Submit(app, "login-submit");

        Clock.Advance(TimeSpan.FromSeconds(29));
        Assert.True(Element(app, "login-submit").HasAttribute("disabled"));
        Clock.Advance(TimeSpan.FromSeconds(2));

        SeesText(app, "The server did not answer in time.");
        Assert.False(Element(app, "login-submit").HasAttribute("disabled"));
    }

    [Fact]
    public void A_server_that_cannot_be_reached_at_start_gives_a_message_and_retry()
    {
        Api.Unreachable("GET /api/session");
        Api.On("GET /api/boards", new List<BoardSummaryDto>());
        var app = Open();
        SeesText(app, "The server cannot be reached.");

        Api.On("GET /api/session", Alice);
        Click(app, "retry");

        app.WaitForElement(TestId("logout"));
    }

    [Fact]
    public void An_ended_session_leads_to_the_sign_in_page()
    {
        Api.Refuse("GET /api/boards", HttpStatusCode.Unauthorized);

        var app = Open();

        app.WaitForElement(TestId("login-submit"));
        Assert.Equal("login", Path);
    }

    [Fact]
    public void Sign_out_returns_to_the_sign_in_page()
    {
        Api.On("GET /api/boards", new List<BoardSummaryDto>());
        Api.On("DELETE /api/session");
        var app = Open();

        Click(app, "logout");

        app.WaitForElement(TestId("login-submit"));
        Assert.Equal("login", Path);
        Assert.Equal(1, Api.Count("DELETE /api/session"));
    }
}
