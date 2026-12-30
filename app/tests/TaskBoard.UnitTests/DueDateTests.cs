using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public sealed class DueDateTests
{
    private static readonly DateOnly Today = new(2026, 12, 28);

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    public void A_date_is_overdue_only_when_it_is_before_today(int offset, bool overdue) =>
        Assert.Equal(overdue, DueDates.IsOverdue(Today.AddDays(offset), Today));

    [Fact]
    public void Dates_are_written_as_in_the_reference()
    {
        Assert.Equal("30 Dec", DueDates.Short(new DateOnly(2026, 12, 30)));
        Assert.Equal("1 Jan", DueDates.Short(new DateOnly(2027, 1, 1)));
    }
}
