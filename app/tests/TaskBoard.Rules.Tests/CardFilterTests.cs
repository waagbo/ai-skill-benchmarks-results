using TaskBoard.Shared.Rules;

namespace TaskBoard.Rules.Tests;

public sealed class CardFilterTests
{
    [Theory]
    [InlineData("pricing")]
    [InlineData("PRICING PAGE")]
    [InlineData("three tiers")]
    [InlineData("ÅNGSTRÖM")]
    public void The_text_is_found_in_the_title_or_the_description_ignoring_case(string text) =>
        Assert.True(new CardFilter { Text = text }.Matches("Design the Pricing page", "Three Tiers, ångström", []));

    [Fact]
    public void A_Card_with_the_text_in_neither_is_hidden() =>
        Assert.False(new CardFilter { Text = "blog" }.Matches("Design the pricing page", "Three tiers", []));

    private static readonly Guid Design = Guid.NewGuid(), Content = Guid.NewGuid(), Research = Guid.NewGuid();

    [Fact]
    public void With_several_Labels_selected_a_Card_with_any_of_them_is_shown()
    {
        var filter = new CardFilter().Toggle(Design).Toggle(Content);

        Assert.True(filter.Matches("Card", "", [Design]));
        Assert.True(filter.Matches("Card", "", [Research, Content]));
        Assert.False(filter.Matches("Card", "", [Research]));
        Assert.False(filter.Matches("Card", "", []));
    }

    [Fact]
    public void A_Label_switched_off_again_no_longer_filters()
    {
        var filter = new CardFilter().Toggle(Design).Toggle(Design);

        Assert.False(filter.IsSelected(Design));
        Assert.True(filter.Matches("Card", "", []));
    }

    [Fact]
    public void Text_and_Labels_apply_together()
    {
        var filter = new CardFilter { Text = "audit" }.Toggle(Design);

        Assert.True(filter.Matches("Accessibility audit", "", [Design]));
        Assert.False(filter.Matches("Accessibility audit", "", [Research]));
        Assert.False(filter.Matches("Pricing page", "", [Design]));
    }

    [Fact]
    public void A_filter_is_on_with_text_or_a_Label()
    {
        Assert.False(new CardFilter().IsOn);
        Assert.True(new CardFilter { Text = "a" }.IsOn);
        Assert.True(new CardFilter().Toggle(Design).IsOn);
        Assert.False(new CardFilter().Toggle(Design).Toggle(Design).IsOn);
    }

    [Fact]
    public void Blank_text_is_no_filter_and_spaces_around_the_text_do_not_count()
    {
        Assert.False(new CardFilter { Text = "  " }.IsOn);
        Assert.True(new CardFilter { Text = "  " }.Matches("Card", "", []));
        Assert.True(new CardFilter { Text = " audit " }.Matches("Audit", "", []));
    }
}
