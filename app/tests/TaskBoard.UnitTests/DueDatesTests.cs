using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public class DueDatesTests
{
    private static readonly DateOnly Today = new(2026, 12, 30);

    [Theory]
    [InlineData("2026-12-29", true)]
    [InlineData("2026-12-30", false)]
    [InlineData("2026-12-31", false)]
    [InlineData(null, false)]
    public void A_card_is_overdue_when_its_date_is_before_today(string? due, bool overdue) =>
        Assert.Equal(overdue, DueDates.IsOverdue(due is null ? null : DateOnly.Parse(due), Today));

    [Theory]
    [InlineData("2026-12-30", "30 Dec")]
    [InlineData("2026-01-05", "5 Jan")]
    [InlineData("2027-01-11", "11 Jan 2027")]
    public void The_year_is_shown_when_it_is_not_the_current_one(string due, string expected) =>
        Assert.Equal(expected, DueDates.Format(DateOnly.Parse(due), Today));
}
