using TaskBoard.Shared.Api;

namespace TaskBoard.Shared.Tests;

public class CardContentTests
{
    private static readonly CardContent Card = new(Guid.NewGuid(), "Title", "Text", new DateOnly(2026, 12, 30));

    [Fact]
    public void The_space_around_a_title_is_no_change() =>
        Assert.Equal(Card, (Card with { Title = "  Title \t" }).Stored());

    [Fact]
    public void No_description_is_an_empty_one() =>
        Assert.Equal((Card with { Description = "" }).Stored(), (Card with { Description = null }).Stored());

    [Fact]
    public void A_description_is_kept_as_typed() =>
        Assert.Equal("  Text\n", (Card with { Description = "  Text\n" }).Stored().Description);

    [Fact]
    public void Every_field_is_part_of_the_content()
    {
        CardContent[] changed =
        [
            Card with { ListId = Guid.NewGuid() },
            Card with { Title = "Title!" },
            Card with { Description = "Text " },
            Card with { DueDate = null },
            Card with { DueDate = new DateOnly(2026, 12, 31) },
        ];

        Assert.All(changed, other => Assert.NotEqual(Card, other.Stored()));
    }

    private static readonly Guid Red = Guid.NewGuid(), Blue = Guid.NewGuid();

    private static CardContent WithParts() => Card with
    {
        LabelIds = [Red, Blue],
        Checklist = [new(Red, "First", true), new(Blue, "Second", false)],
        AssigneeIds = [Red, Blue],
    };

    [Fact]
    public void Parts_compare_by_what_is_in_them()
    {
        Assert.Equal(WithParts(), WithParts());
        Assert.Equal(WithParts().GetHashCode(), WithParts().GetHashCode());
        Assert.Equal(Card with { LabelIds = [], Checklist = [], AssigneeIds = [] }, Card);
    }

    [Fact]
    public void Who_is_assigned_has_no_order() =>
        Assert.Equal(WithParts(), WithParts() with { AssigneeIds = [Blue, Red] });

    [Fact]
    public void The_space_around_an_item_and_a_choice_made_twice_are_no_change() =>
        Assert.Equal(
            WithParts().Stored(),
            (WithParts() with
            {
                LabelIds = [Red, Blue, Red],
                Checklist = [new(Red, " First ", true), new(Blue, "Second\t", false)],
                AssigneeIds = [Blue, Red, Blue],
            }).Stored());

    [Fact]
    public void Every_part_is_part_of_the_content()
    {
        CardContent[] changed =
        [
            WithParts() with { LabelIds = [Red] },
            WithParts() with { LabelIds = [Blue, Red] },
            WithParts() with { Checklist = [new(Red, "First", true)] },
            WithParts() with { Checklist = [new(Blue, "Second", false), new(Red, "First", true)] },
            WithParts() with { Checklist = [new(Red, "First!", true), new(Blue, "Second", false)] },
            WithParts() with { Checklist = [new(Red, "First", false), new(Blue, "Second", false)] },
            WithParts() with { Checklist = [new(Guid.NewGuid(), "First", true), new(Blue, "Second", false)] },
            WithParts() with { AssigneeIds = [Red] },
            WithParts() with { AssigneeIds = [Red, Guid.NewGuid()] },
        ];

        Assert.All(changed, other => Assert.NotEqual(WithParts(), other));
    }
}
