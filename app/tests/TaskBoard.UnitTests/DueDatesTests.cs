using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public sealed class DueDatesTests
{
    private static readonly DateOnly Today = new(2026, 12, 28);

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    public void A_card_is_overdue_from_the_day_after_its_due_date(int daysFromToday, bool overdue)
    {
        Assert.Equal(overdue, DueDates.IsOverdue(Today.AddDays(daysFromToday), Today));
    }

    [Fact]
    public void The_board_writes_a_date_as_day_and_month()
    {
        Assert.Equal("11 Jan", DueDates.Short(new DateOnly(2027, 1, 11)));
    }
}
