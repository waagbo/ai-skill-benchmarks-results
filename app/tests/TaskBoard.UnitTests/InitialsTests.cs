using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public class InitialsTests
{
    [Theory]
    [InlineData("Alice Berg", "AB")]
    [InlineData("bob lind", "BL")]
    [InlineData("Anna Maria de la Cruz", "AC")]
    [InlineData("  Carol  ", "C")]
    [InlineData("", "?")]
    public void Takes_the_first_letter_of_the_first_and_last_name(string name, string expected) =>
        Assert.Equal(expected, Initials.Of(name));
}
