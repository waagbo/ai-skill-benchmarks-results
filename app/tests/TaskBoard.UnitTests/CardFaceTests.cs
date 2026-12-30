using TaskBoard.Client.State;

namespace TaskBoard.UnitTests;

public sealed class DueDateTests
{
    private static readonly DateOnly Today = new(2026, 12, 28);

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)] // overdue from the day after the due date
    [InlineData(1, false)]
    public void Is_overdue_when_the_due_date_is_before_today(int days, bool overdue) =>
        Assert.Equal(overdue, DueDates.IsOverdue(Today.AddDays(days), Today));

    [Theory]
    [InlineData(2026, 12, 30, "30 Dec")]
    [InlineData(2027, 1, 5, "5 Jan")]
    public void Is_shown_as_day_and_month(int year, int month, int day, string expected) =>
        Assert.Equal(expected, DueDates.Format(new DateOnly(year, month, day)));
}

public sealed class ProgressTests
{
    [Theory]
    [InlineData(3, 5, "3 of 5", false)]
    [InlineData(4, 4, "4 of 4", true)]
    [InlineData(0, 0, "0 of 0", false)]
    public void Is_complete_only_when_every_one_of_some_items_is_done(int done, int total, string text, bool complete)
    {
        Assert.Equal(text, Progress.Text(done, total));
        Assert.Equal(complete, Progress.IsComplete(done, total));
    }
}
