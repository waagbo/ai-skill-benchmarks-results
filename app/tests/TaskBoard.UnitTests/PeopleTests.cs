using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public class PeopleTests
{
    [Theory]
    [InlineData("Alice Berg", "AB")]
    [InlineData("Bob Lind", "BL")]
    [InlineData("  cher  ", "C")]
    [InlineData("Anna Maria von Berg", "AB")]
    [InlineData("", "?")]
    public void Initials_come_from_the_first_and_last_word(string name, string expected) =>
        Assert.Equal(expected, People.Initials(name));

    [Theory]
    [InlineData("Alice Berg", AvatarColor.Green)]
    [InlineData("Bob Lind", AvatarColor.Peach)]
    public void The_seeded_people_get_the_avatar_colours_in_the_design(string name, AvatarColor expected) =>
        Assert.Equal(expected, People.ColorOf(name));
}
