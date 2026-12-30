using System.Globalization;
using TaskBoard.Contracts;

namespace TaskBoard.UnitTests;

public sealed class CardRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 29);

    [Theory]
    [InlineData(-30, true)]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    public void A_card_is_overdue_when_its_date_is_before_today(int daysFromToday, bool overdue) =>
        Assert.Equal(overdue, DueDates.IsOverdue(Today.AddDays(daysFromToday), Today));

    [Fact]
    public void A_card_without_a_date_is_never_overdue() => Assert.False(DueDates.IsOverdue(null, Today));

    [Theory]
    [InlineData(2026, 12, 30, "30 Dec")]
    [InlineData(2027, 1, 5, "5 Jan")]
    public void A_date_is_shown_as_day_and_month_in_english_whatever_the_browser_language(
        int year, int month, int day, string expected)
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("nb-NO");
        try
        {
            Assert.Equal(expected, DueDates.Format(new DateOnly(year, month, day)));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Theory]
    [InlineData(new[] { true, true, true, false, false }, "3 of 5", false)]
    [InlineData(new[] { true, true }, "2 of 2", true)]
    [InlineData(new[] { false }, "0 of 1", false)]
    public void Progress_counts_the_done_items_and_is_complete_when_all_are(
        bool[] done, string text, bool complete)
    {
        var progress = ChecklistProgress.Of(Items(done));

        Assert.Equal(text, progress?.ToString());
        Assert.Equal(complete, progress?.IsComplete);
    }

    [Fact]
    public void A_card_without_items_shows_no_progress() => Assert.Null(ChecklistProgress.Of([]));

    private static List<ChecklistItemDto> Items(bool[] done) =>
        [.. done.Select(d => new ChecklistItemDto(Guid.NewGuid(), "item", d))];
}
