using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public sealed class CardFilterTests
{
    private static readonly Guid Design = Guid.NewGuid();
    private static readonly Guid Research = Guid.NewGuid();
    private static readonly Guid Content = Guid.NewGuid();

    private static readonly CardDto Audit = new(
        Guid.NewGuid(), "Accessibility audit", "Check the Contrast", null, 0, 0, [Design, Research], [], 0);

    private static bool Matches(string text, params Guid[] labels) => CardFilter.Matches(Audit, text, labels);

    [Theory]
    [InlineData("", true)]
    [InlineData("   ", true)]
    [InlineData("AUDIT", true)]
    [InlineData("contrast", true)]
    [InlineData("y aud", true)]
    [InlineData("pricing", false)]
    public void The_text_is_looked_for_in_title_and_description_in_any_letter_case(string text, bool shown)
    {
        Assert.Equal(shown, Matches(text));
    }

    [Fact]
    public void With_several_labels_a_card_needs_one_of_them()
    {
        Assert.True(Matches("", Content, Research));
        Assert.False(Matches("", Content));
    }

    [Fact]
    public void With_text_and_labels_a_card_needs_the_text_and_one_of_the_labels()
    {
        Assert.True(Matches("audit", Design));
        Assert.False(Matches("audit", Content));
        Assert.False(Matches("pricing", Design));
    }
}
