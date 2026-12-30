using TaskBoard.Shared;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.UnitTests;

public class CardValidationTests
{
    private static SaveCardRequest Card(string title = "Title", string description = "") =>
        new(Version: 0, title, description, ListId: Guid.NewGuid(), DueDate: null, Checklist: [], LabelIds: [], AssigneeIds: []);

    [Theory]
    [InlineData(" ")]
    [InlineData(null)]
    public void A_checklist_item_needs_a_text(string? text) =>
        Assert.Contains("Checklist", CardValidation.Check(Card() with { Checklist = [new(null, text!, false)] }).Keys);

    [Theory]
    [InlineData(500, true)]
    [InlineData(501, false)]
    public void A_checklist_item_has_a_maximum_length(int length, bool valid) => Assert.Equal(
        valid, CardValidation.Check(Card() with { Checklist = [new(null, new string('a', length), false)] }).Count == 0);

    [Fact]
    public void A_card_with_a_title_is_valid() => Assert.Empty(CardValidation.Check(Card()));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void A_title_is_required(string title) => Assert.Contains("Title", CardValidation.Check(Card(title)).Keys);

    [Fact]
    public void Title_and_description_have_maximum_lengths()
    {
        var errors = CardValidation.Check(Card(new string('a', 201), new string('b', 5001)));

        Assert.Equal(["Description", "Title"], errors.Keys.Order());
    }

    [Fact]
    public void The_limits_themselves_are_allowed() =>
        Assert.Empty(CardValidation.Check(Card(new string('a', 200), new string('b', 5000))));

    [Fact]
    public void A_line_break_counts_as_one_character() =>
        Assert.Empty(CardValidation.Check(Card(description: string.Concat(Enumerable.Repeat("a\r\n", 2500)))));
}
