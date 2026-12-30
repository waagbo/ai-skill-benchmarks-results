using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public sealed class InitialsTests
{
    [Theory]
    [InlineData("Alice Berg", "AB")]
    [InlineData("bob von lind", "BL")]
    [InlineData("Cher", "C")]
    [InlineData("  ", "?")]
    public void Takes_the_first_and_last_word(string name, string expected) => Assert.Equal(expected, Initials.Of(name));
}
