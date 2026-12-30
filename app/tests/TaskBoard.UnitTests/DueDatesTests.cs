using TaskBoard.Client.Services;

namespace TaskBoard.UnitTests;

public class DueDatesTests
{
    private static readonly DateOnly Today = new(2026, 12, 28);

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    public void A_card_is_overdue_from_the_day_after_its_due_date(int days, bool overdue) =>
        Assert.Equal(overdue, DueDates.IsOverdue(Today.AddDays(days), Today));

    [Theory]
    [InlineData("2026-12-30", "30 Dec")]
    [InlineData("2027-01-11", "11 Jan")]
    [InlineData("2028-01-11", "11 Jan 2028")]
    [InlineData("2025-03-01", "1 Mar 2025")]
    public void The_year_shows_only_for_dates_far_from_today(string due, string shown) =>
        Assert.Equal(shown, DueDates.Short(DateOnly.Parse(due), Today));
}
