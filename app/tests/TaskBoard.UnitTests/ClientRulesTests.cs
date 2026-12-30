using System.Net;
using TaskBoard.Client.State;
using TaskBoard.Contracts;

namespace TaskBoard.UnitTests;

public sealed class ReturnPathTests
{
    private const string Base = "http://localhost:5080/";

    [Theory]
    [InlineData("boards/abc", "boards/abc")]
    [InlineData("/boards/abc?x=1", "boards/abc?x=1")]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("//evil.example/x", "")]
    [InlineData("\\\\evil.example", "")]
    [InlineData("https://evil.example", "")]
    [InlineData("javascript:alert(1)", "")]
    [InlineData("login", "")]
    [InlineData("login?returnUrl=boards", "")]
    public void Leads_to_a_page_of_this_app(string? requested, string expected) =>
        Assert.Equal(Base + expected, ReturnPath.Resolve(Base, requested));

    [Theory]
    [InlineData("./https://evil.example")]
    [InlineData(".///evil.example")]
    [InlineData("./javascript:alert(1)")]
    [InlineData("x/..//evil.example")]
    [InlineData("%2e/https://evil.example")]
    [InlineData("\t//evil.example")]
    [InlineData(" //evil.example")]
    public void Never_leaves_this_app_whatever_is_asked_for(string requested) =>
        Assert.StartsWith(Base, ReturnPath.Resolve(Base, requested));
}

public sealed class InitialsTests
{
    [Theory]
    [InlineData("Alice Berg", "AB")]
    [InlineData("Bob Lind", "BL")]
    [InlineData("  cher ", "C")]
    [InlineData("Mary Jane van Dyke", "MD")]
    [InlineData("", "?")]
    public void Takes_the_first_and_last_name(string name, string expected) => Assert.Equal(expected, Initials.Of(name));

    [Fact]
    public void Colours_the_seeded_users_as_in_the_reference()
    {
        Assert.Equal("green", Initials.ColorOf("Alice Berg"));
        Assert.Equal("orange", Initials.ColorOf("Bob Lind"));
    }
}

public sealed class ErrorMessageTests
{
    [Theory]
    [InlineData(HttpStatusCode.NotFound, null, "This is no longer available.")]
    [InlineData(HttpStatusCode.Conflict, "Move or archive the cards first.", "Move or archive the cards first.")]
    [InlineData(HttpStatusCode.Unauthorized, "Email or password is incorrect.", "Email or password is incorrect.")]
    [InlineData(HttpStatusCode.Forbidden, null, "You are not allowed to do that on this board.")]
    [InlineData(HttpStatusCode.Unauthorized, null, "You have been signed out.")]
    [InlineData(HttpStatusCode.BadGateway, null, "The server cannot be reached. Try again.")]
    [InlineData(HttpStatusCode.ServiceUnavailable, null, "The server cannot be reached. Try again.")]
    [InlineData(HttpStatusCode.GatewayTimeout, null, "The server cannot be reached. Try again.")]
    [InlineData(HttpStatusCode.TooManyRequests, null, "Too many attempts. Wait a minute and try again.")]
    [InlineData(HttpStatusCode.InternalServerError, "secret stack trace", "Something went wrong. Try again.")]
    public void Says_what_happened(HttpStatusCode status, string? detail, string expected) =>
        Assert.Equal(expected, ErrorMessages.For(status, detail));
}

public sealed class ViewerScreenTests
{
    [Theory]
    [InlineData(BoardRole.Owner, true)]
    [InlineData(BoardRole.Editor, true)]
    [InlineData(BoardRole.Viewer, false)]
    public void The_screen_offers_changes_only_to_those_who_may_make_them(BoardRole role, bool offered) =>
        Assert.Equal(offered, new BoardDetail(Guid.NewGuid(), "Board", role, [], [], []).CanEdit());
}
