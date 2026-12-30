using TaskBoard.Client.Rules;

namespace TaskBoard.UnitTests;

public sealed class InitialsTests
{
    [Theory]
    [InlineData("Alice Berg", "AB")]
    [InlineData("bob lind", "BL")]
    [InlineData("Anne Marie Olsen", "AO")]
    [InlineData("Cher", "C")]
    [InlineData("  ", "?")]
    public void Initials_are_the_first_and_last_name(string name, string expected) =>
        Assert.Equal(expected, Initials.Of(name));
}
