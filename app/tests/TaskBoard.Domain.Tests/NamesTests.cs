using TaskBoard.Domain;

namespace TaskBoard.Domain.Tests;

public sealed class NamesTests
{
    [Theory]
    [InlineData("Launch", "Launch")]
    [InlineData("  Launch plan  ", "Launch plan")]
    public void A_name_is_trimmed(string input, string expected)
    {
        Assert.True(Names.TryNormalize(input, Limits.BoardName, out var name));
        Assert.Equal(expected, name);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void A_name_is_required(string? input) =>
        Assert.False(Names.TryNormalize(input, Limits.BoardName, out _));

    [Fact]
    public void A_name_cannot_exceed_its_limit()
    {
        Assert.True(Names.TryNormalize(new string('a', 100), Limits.BoardName, out _));
        Assert.False(Names.TryNormalize(new string('a', 101), Limits.BoardName, out _));
    }
}
