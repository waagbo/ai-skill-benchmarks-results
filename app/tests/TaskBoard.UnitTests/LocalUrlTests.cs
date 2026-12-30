using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public class LocalUrlTests
{
    [Theory]
    [InlineData("/", true)]
    [InlineData("/boards/5?x=1", true)]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("boards", false)]
    [InlineData("https://elsewhere.example", false)]
    [InlineData("//elsewhere.example", false)]
    [InlineData("/\\elsewhere.example", false)]
    [InlineData("/\t/elsewhere.example", false)]
    public void Only_paths_on_this_site_may_be_returned_to(string? url, bool expected) =>
        Assert.Equal(expected, LocalUrl.IsLocal(url));
}
