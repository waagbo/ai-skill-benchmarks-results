using TaskBoard.Client.Services;

namespace TaskBoard.UnitTests;

public class AvatarsTests
{
    [Theory]
    [InlineData("Alice Berg", "AB")]
    [InlineData("bob", "B")]
    [InlineData("Carol van der Dahl", "CD")]
    [InlineData("   ", "?")]
    public void Initials_come_from_the_first_and_last_name(string name, string initials) =>
        Assert.Equal(initials, Avatars.Initials(name));
}
