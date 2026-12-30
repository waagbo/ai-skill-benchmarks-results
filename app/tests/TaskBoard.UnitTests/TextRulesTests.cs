using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public sealed class TextRulesTests
{
    [Theory]
    [InlineData("Alice Berg", "AB")]
    [InlineData("  bob   van der lind ", "BL")]
    [InlineData("Carol", "C")]
    [InlineData("", "?")]
    public void Initials_come_from_the_first_and_last_word(string name, string expected) =>
        Assert.Equal(expected, Initials.From(name));

    [Theory]
    [InlineData("/boards/1", "/boards/1")]
    [InlineData("/", "/")]
    public void A_local_return_address_is_kept(string url, string expected) =>
        Assert.Equal(expected, ReturnUrl.Sanitize(url));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("https://evil.test/")]
    [InlineData("//evil.test")]
    [InlineData("/\\evil.test")]
    [InlineData("/\t/evil.test")]
    [InlineData("javascript:alert(1)")]
    [InlineData("boards/1")]
    public void An_address_that_could_leave_the_site_becomes_the_start_page(string? url) =>
        Assert.Equal("/", ReturnUrl.Sanitize(url));
}
