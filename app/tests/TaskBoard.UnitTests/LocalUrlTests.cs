using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public class LocalUrlTests
{
    [Theory]
    [InlineData("/")]
    [InlineData("/boards/123")]
    [InlineData("/boards/123?x=1")]
    public void A_path_in_this_application_is_kept(string url) => Assert.Equal(url, LocalUrl.OrHome(url));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("boards")]
    [InlineData("https://evil.example/")]
    [InlineData("//evil.example/")]
    [InlineData("/\\evil.example/")]
    [InlineData("/\t/evil.example")]
    [InlineData("/\n/evil.example")]
    public void Anything_that_could_lead_elsewhere_becomes_the_front_page(string? url) =>
        Assert.Equal("/", LocalUrl.OrHome(url));
}
