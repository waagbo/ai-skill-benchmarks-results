namespace TaskBoard.Rules.Tests;

public class NamesTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void An_empty_name_is_refused(string? name) =>
        Assert.Equal("Enter a name.", Names.Problem(name));

    [Fact]
    public void A_name_of_200_characters_is_accepted() =>
        Assert.Null(Names.Problem(new string('a', 200)));

    [Fact]
    public void A_name_of_201_characters_is_refused() =>
        Assert.Equal("A name can be at most 200 characters.", Names.Problem(new string('a', 201)));

    [Fact]
    public void Surrounding_spaces_do_not_count() =>
        Assert.Null(Names.Problem("  " + new string('a', 200) + "  "));

    [Fact]
    public void A_name_with_a_null_character_which_can_t_be_stored_is_refused() =>
        Assert.Equal("A name can't contain the null character.", Names.Problem("a\0b"));

    [Theory]
    [InlineData("pasted\tfrom a sheet")]
    [InlineData("two\nlines")]
    [InlineData("rings a \u0007 bell")]
    public void A_name_may_hold_any_other_control_character(string name) =>
        Assert.Null(Names.Problem(name));

    [Theory]
    [InlineData("Review")]
    [InlineData("REVIEW")]
    [InlineData("  review ")]
    public void A_name_already_in_use_is_taken_whatever_its_case(string name) =>
        Assert.True(Names.IsTaken(name, ["Backlog", "Review"]));

    [Fact]
    public void A_name_that_only_begins_like_another_is_free() =>
        Assert.False(Names.IsTaken("Review 2", ["Backlog", "Review"]));
}
