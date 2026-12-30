using TaskBoard.Shared.People;

namespace TaskBoard.Shared.Tests;

public class InitialsTests
{
    [Theory]
    [InlineData("Alice Berg", "AB")]
    [InlineData("bob lind", "BL")]
    [InlineData("Carol", "C")]
    [InlineData("  Anna  Maria Holm ", "AH")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Initials_are_the_first_letters_of_the_first_and_last_name(string? name, string initials) =>
        Assert.Equal(initials, Initials.Of(name));
}
