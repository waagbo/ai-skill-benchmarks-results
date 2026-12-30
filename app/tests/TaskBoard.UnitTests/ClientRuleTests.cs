using TaskBoard.Client.Services;
using TaskBoard.Contracts;
using Xunit;

namespace TaskBoard.UnitTests;

/// <summary>The rules that are applied in the browser.</summary>
public sealed class ClientRuleTests
{
    private static readonly Guid Design = Guid.NewGuid();
    private static readonly Guid Content = Guid.NewGuid();

    [Theory]
    [InlineData(null, true)]
    [InlineData("  ", true)]
    [InlineData("pricing", true)]
    [InlineData(" PRICING ", true)]
    [InlineData("yearly price", true)]
    [InlineData("blog", false)]
    public void The_text_filter_searches_title_and_description(string? text, bool matches)
    {
        var card = Make.Dto("Design the pricing page", "Show the yearly price first.");

        Assert.Equal(matches, CardFilter.Matches(card, text, []));
    }

    [Fact]
    public void With_several_labels_chosen_a_card_needs_any_of_them()
    {
        var card = Make.Dto("Card", labels: Design);

        Assert.True(CardFilter.Matches(card, null, [Design]));
        Assert.True(CardFilter.Matches(card, null, [Content, Design]));
        Assert.False(CardFilter.Matches(card, null, [Content]));
        Assert.False(CardFilter.Matches(Make.Dto("No labels"), null, [Content]));
    }

    [Fact]
    public void Text_and_labels_must_both_match()
    {
        var card = Make.Dto("Accessibility audit", labels: Design);

        Assert.True(CardFilter.Matches(card, "audit", [Design]));
        Assert.False(CardFilter.Matches(card, "audit", [Content]));
        Assert.False(CardFilter.Matches(card, "blog", [Design]));
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    public void A_card_is_overdue_from_the_day_after_its_due_date(int daysFromToday, bool overdue)
    {
        var today = new DateOnly(2027, 1, 1);

        Assert.Equal(overdue, CardView.IsOverdue(today.AddDays(daysFromToday), today));
    }

    [Fact]
    public void A_date_has_a_year_only_when_it_is_far_away()
    {
        var today = new DateOnly(2026, 12, 29);

        Assert.Equal("11 Jan", CardView.Date(new DateOnly(2027, 1, 11), today));
        Assert.Equal("1 Feb 2028", CardView.Date(new DateOnly(2028, 2, 1), today));
    }

    [Theory]
    [InlineData("/boards/123", "./boards/123")]
    [InlineData("/", "./")]
    [InlineData(null, "")]
    [InlineData("boards/123", "")]
    [InlineData("https://example.com/", "")]
    [InlineData("javascript:alert(1)", "")]
    [InlineData("/javascript:alert(1)", "./javascript:alert(1)")]
    [InlineData("/https://example.com/", "./https://example.com/")]
    [InlineData("//example.com/", "./example.com/")]
    [InlineData("/\\example.com", "./\\example.com")]
    public void After_signing_in_the_user_stays_in_the_app(string? returnUrl, string expected)
    {
        var target = ReturnUrl.Local(returnUrl);

        Assert.Equal(expected, target);

        // Whatever was asked for, the result is an address below that of the app.
        var app = new Uri("http://localhost:5080/");
        Assert.StartsWith(app.AbsoluteUri, new Uri(app, target).AbsoluteUri);
    }

    [Fact]
    public void A_dropped_card_is_shown_where_the_server_will_put_it()
    {
        var (first, second, moved) = (Make.Dto("first"), Make.Dto("second"), Make.Dto("moved"));
        var (from, to) = (new ListDto(Guid.NewGuid(), "From", [moved]), new ListDto(Guid.NewGuid(), "To", [first, second]));
        var board = new BoardDto(Guid.NewGuid(), "Board", true, [], [], [from, to]);

        var after = BoardEdits.MoveCard(board, moved.Id, to.Id, second.Id);

        Assert.Empty(after.Lists[0].Cards);
        Assert.Equal(["first", "moved", "second"], after.Lists[1].Cards.Select(c => c.Title));

        // So that the user can move it again before the server has answered.
        Assert.Equal(1, after.Lists[1].Cards[1].MoveCount);
    }
}
