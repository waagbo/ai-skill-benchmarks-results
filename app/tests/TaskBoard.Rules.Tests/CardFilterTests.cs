namespace TaskBoard.Rules.Tests;

public class CardFilterTests
{
    [Theory]
    [InlineData("pricing")]
    [InlineData("DESIGN THE")]
    public void The_text_filter_matches_the_title_ignoring_case(string text) =>
        Assert.True(new CardFilter(text).Matches("Design the pricing page", "", []));

    [Fact]
    public void A_card_without_the_text_is_hidden() =>
        Assert.False(new CardFilter("blog").Matches("Design the pricing page", "", []));

    [Fact]
    public void The_text_filter_matches_the_description_ignoring_case() =>
        Assert.True(new CardFilter("stripe").Matches("Design the pricing page", "Payments go through Stripe.", []));

    private static readonly Guid Content = Guid.NewGuid();
    private static readonly Guid Design = Guid.NewGuid();
    private static readonly Guid Research = Guid.NewGuid();

    [Fact]
    public void With_several_labels_selected_a_card_shows_if_it_has_any_of_them()
    {
        var filter = new CardFilter("").Toggle(Content).Toggle(Design);

        Assert.True(filter.Matches("Card", "", [Design]));
        Assert.True(filter.Matches("Card", "", [Research, Content]));
        Assert.False(filter.Matches("Card", "", [Research]));
        Assert.False(filter.Matches("Card", "", []));
    }

    [Fact]
    public void A_card_must_match_both_the_text_and_the_labels()
    {
        var filter = new CardFilter("pricing").Toggle(Design);

        Assert.True(filter.Matches("Design the pricing page", "", [Design]));
        Assert.False(filter.Matches("Design the pricing page", "", [Content]));
        Assert.False(filter.Matches("Write the redirect map", "", [Design]));
    }

    [Fact]
    public void Selecting_a_label_again_takes_it_out_of_the_filter()
    {
        var filter = new CardFilter("").Toggle(Content).Toggle(Design).Toggle(Content);

        Assert.False(filter.Matches("Card", "", [Content]));
        Assert.True(filter.Matches("Card", "", [Design]));
    }

    [Fact]
    public void Without_a_filter_every_card_is_visible() =>
        Assert.True(CardFilter.None.Matches("Card", "", []));
}
