using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public sealed class InitialsTests
{
    [Theory]
    [InlineData("Alice Berg", "AB")]
    [InlineData("bob", "B")]
    [InlineData("Carol  van der Dahl", "CD")]
    [InlineData("Émile Zola", "ÉZ")]
    public void The_initials_are_the_first_letters_of_the_first_and_last_word(string name, string initials)
    {
        Assert.Equal(initials, Initials.Of(name));
    }
}
