using Bunit;
using TaskBoard.Shared;

namespace TaskBoard.ComponentTests;

public sealed class FilterTests : BoardPageTest
{
    private static string Chip(LabelDto label) => $".filters [data-label='{label.Name}']";

    [Fact]
    public void Typing_shows_the_cards_with_that_text_and_counts_them()
    {
        var screen = Open();

        screen.Type(Id("filter-text"), "old ADDRESSES");

        Assert.Equal(["Write the redirect map"], Titles(screen, "Backlog"));
        Assert.Empty(Titles(screen, "In progress"));
        Assert.Equal("1", Count(screen, "Backlog"));
        Assert.Equal("0", Count(screen, "In progress"));
    }

    [Fact]
    public void A_label_is_pressed_to_filter_and_pressed_again_to_stop()
    {
        var screen = Open();
        Assert.Equal(["Content", "Development"],
            screen.FindAll(".filters [data-label]").Select(b => b.Text()));

        screen.Find(Chip(Sample.Content)).Click();

        Assert.Equal("true", screen.Find(Chip(Sample.Content)).GetAttribute("aria-pressed"));
        Assert.Equal(["Write the redirect map"], Titles(screen, "Backlog"));
        Assert.Equal(["Move the blog"], Titles(screen, "In progress"));
        Assert.Empty(Titles(screen, "Done"));

        screen.Find(Chip(Sample.Content)).Click();

        Assert.Equal("1", Count(screen, "Done"));
    }

    [Fact]
    public void Labels_add_up_and_text_narrows()
    {
        var screen = Open();

        screen.Find(Chip(Sample.Content)).Click();
        screen.Find(Chip(Sample.Development)).Click();
        Assert.Equal(["Set up staging"], Titles(screen, "Done"));
        screen.Type(Id("filter-text"), "blog");

        Assert.Equal(["Move the blog"], Titles(screen, "In progress"));
        Assert.Empty(Titles(screen, "Done"));
        Assert.Empty(Titles(screen, "Backlog"));
    }
}
