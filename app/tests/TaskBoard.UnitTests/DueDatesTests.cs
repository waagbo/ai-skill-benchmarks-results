using TaskBoard.Client.Rules;

namespace TaskBoard.UnitTests;

public sealed class DueDatesTests
{
    private static readonly DateOnly Today = new(2026, 12, 28);

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    public void A_card_is_overdue_only_before_today(int offset, bool overdue) =>
        Assert.Equal(overdue, DueDates.IsOverdue(Today.AddDays(offset), Today));

    [Theory]
    [InlineData("2026-12-30", "30 Dec")]
    [InlineData("2027-01-11", "11 Jan")]
    [InlineData("2027-11-28", "28 Nov")]
    [InlineData("2027-11-29", "29 Nov 2027")]
    [InlineData("2025-12-01", "1 Dec 2025")]
    public void The_year_is_added_more_than_11_months_away(string due, string text) =>
        Assert.Equal(text, DueDates.Format(DateOnly.Parse(due), Today));
}
