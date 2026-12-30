using TaskBoard.Web.Domain;

namespace TaskBoard.UnitTests;

public sealed class CommentRulesTests
{
    [Fact]
    public void A_comment_is_1_to_2000_characters_of_text()
    {
        Assert.Equal("a", CommentRules.Clean("a"));
        Assert.Equal(new string('a', 2000), CommentRules.Clean(new string('a', 2000)));
        Assert.Null(CommentRules.Clean(new string('a', 2001)));
        Assert.Null(CommentRules.Clean(""));
        Assert.Null(CommentRules.Clean(" \r\n "));
        Assert.Null(CommentRules.Clean(null));
        Assert.Null(CommentRules.Clean("a\0b"));
    }

    [Fact]
    public void Line_breaks_are_kept_and_count_as_one_character()
    {
        Assert.Equal("one\ntwo\n\nthree", CommentRules.Clean("\r\n one\r\ntwo\r\n\r\nthree \n"));
        Assert.NotNull(CommentRules.Clean(new string('a', 1998) + "\r\nb"));
    }
}
