using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public class DueDatesTests
{
    private static readonly DateOnly Today = new(2026, 12, 28);

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    public void Overdue_means_before_today(int daysFromToday, bool expected) =>
        Assert.Equal(expected, DueDates.IsOverdue(Today.AddDays(daysFromToday), Today));

    [Fact]
    public void A_card_without_a_due_date_is_never_overdue() =>
        Assert.False(DueDates.IsOverdue(null, Today));

    [Theory]
    [InlineData(2026, 12, 30, "30 Dec")]
    [InlineData(2027, 1, 1, "1 Jan")]
    public void Dates_show_as_day_and_short_month(int year, int month, int day, string expected) =>
        Assert.Equal(expected, DueDates.Format(new DateOnly(year, month, day)));
}
