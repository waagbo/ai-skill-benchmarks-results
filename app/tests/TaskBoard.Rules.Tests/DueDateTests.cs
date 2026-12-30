using System.Globalization;

namespace TaskBoard.Rules.Tests;

public class DueDateTests
{
    [Theory]
    [InlineData("2026-12-30", false)] // the day before
    [InlineData("2026-12-31", false)] // the day itself
    [InlineData("2027-01-01", true)]  // the day after
    public void A_Card_is_Overdue_from_the_day_after_its_Due_date(string today, bool overdue) =>
        Assert.Equal(
            overdue,
            DueDate.IsOverdue(new DateOnly(2026, 12, 31), DateOnly.Parse(today, CultureInfo.InvariantCulture)));
}
