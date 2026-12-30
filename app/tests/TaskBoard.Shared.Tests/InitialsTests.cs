using TaskBoard.Shared.Rules;

namespace TaskBoard.Shared.Tests;

public class InitialsTests
{
    [Theory]
    [InlineData("Alice Berg", "AB")]
    [InlineData("bob lind", "BL")]
    [InlineData("  Anna  Maria  Karlsson ", "AK")]
    [InlineData("Cher", "C")]
    [InlineData("Émile Zola", "ÉZ")]
    [InlineData("𝒜da Lovelace", "𝒜L")] // A letter of two chars is not cut in half.
    [InlineData("", "")]
    public void Initials_are_the_first_letters_of_the_first_and_last_names(string name, string initials) =>
        Assert.Equal(initials, Initials.Of(name));
}
