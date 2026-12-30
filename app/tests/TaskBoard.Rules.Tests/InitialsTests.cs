namespace TaskBoard.Rules.Tests;

public class InitialsTests
{
    [Theory]
    [InlineData("Alice Berg", "AB")]
    [InlineData("bob lind", "BL")]
    [InlineData("Mary Jane Watson", "MW")]
    [InlineData("  Cher  ", "C")]
    [InlineData("", "")]
    public void Initials_are_the_first_letters_of_the_first_and_last_name(string name, string initials) =>
        Assert.Equal(initials, Initials.Of(name));
}
