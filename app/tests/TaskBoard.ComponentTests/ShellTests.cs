using System.Net;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Client;
using TaskBoard.Client.Layout;
using TaskBoard.Shared;

namespace TaskBoard.ComponentTests;

/// <summary>The frame around every page but sign-in.</summary>
public sealed class ShellTests : ClientTest
{
    private static readonly UserDto Alice = new(Guid.NewGuid(), "Alice Berg", "alice@example.test", 0);

    private NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    private IRenderedComponent<SignedInLayout> Open() =>
        Render<SignedInLayout>(p => p.Add(l => l.Body, "<p id='page'>the page</p>"));

    [Fact]
    public void Without_a_session_a_page_leads_to_sign_in_and_remembers_the_way_back()
    {
        Server.On("GET api/auth/me", HttpStatusCode.Unauthorized);
        Navigation.NavigateTo("boards/123");

        var screen = Open();

        screen.WaitForAssertion(() =>
            Assert.Equal("http://localhost/login?returnUrl=%2Fboards%2F123", Navigation.Uri));
        Assert.Empty(screen.FindAll("#page"));
    }

    [Fact]
    public void The_page_shows_once_the_user_is_known()
    {
        var held = Server.Hold("GET api/auth/me");
        var screen = Open();
        Assert.Contains("Loading", screen.Find("[role=status]").Text());
        Assert.Empty(screen.FindAll("#page"));

        held.Answer(HttpStatusCode.OK, Alice);

        screen.WaitForAssertion(() => Assert.Single(screen.FindAll("#page")));
    }

    [Fact]
    public void Signing_out_ends_the_session_on_the_server_and_opens_sign_in()
    {
        Server.Get("api/auth/me", Alice);
        Server.On("POST api/auth/logout");
        var screen = Open();

        screen.Find(Id("logout")).Click();

        screen.WaitForAssertion(() => Assert.Equal("http://localhost/login", Navigation.Uri));
        Assert.Equal(["POST api/auth/logout"], Server.Changes);
    }

    [Fact]
    public void A_sign_out_that_fails_says_so_and_stays()
    {
        Server.Get("api/auth/me", Alice);
        Server.Break("POST api/auth/logout");
        var screen = Open();

        screen.Find(Id("logout")).Click();

        screen.WaitForAssertion(() => Assert.Contains("still signed in", screen.Find("[role=alert]").Text()));
        Assert.Equal("http://localhost/", Navigation.Uri);
    }

    [Theory]
    [InlineData("/boards/1", "boards/1")]
    [InlineData(null, "")]
    [InlineData("https://evil.example", "")]
    [InlineData("//evil.example", "")]
    [InlineData("/\\evil.example", "")]
    [InlineData("/\t/evil.example", "")]
    public void Sign_in_only_leads_back_to_a_page_of_this_app(string? returnUrl, string opens)
    {
        Assert.Equal(opens, Urls.Local(returnUrl));
    }
}
