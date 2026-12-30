using TaskBoard.Shared.Rules;

namespace TaskBoard.Shared.Tests;

public class DueDateTests
{
    [Theory]
    [InlineData("2026-12-27", "2026-12-28", true)] // The day after the due date.
    [InlineData("2026-12-28", "2026-12-28", false)] // The due date itself.
    [InlineData("2026-12-29", "2026-12-28", false)]
    [InlineData("2026-12-31", "2027-01-01", true)] // Over a year's end.
    [InlineData("2025-12-28", "2026-12-28", true)]
    public void A_card_is_overdue_from_the_day_after_its_due_date(string due, string today, bool overdue) =>
        Assert.Equal(overdue, DueDate.IsOverdue(DateOnly.Parse(due), DateOnly.Parse(today)));

    [Fact]
    public void A_card_without_a_due_date_is_never_overdue() =>
        Assert.False(DueDate.IsOverdue(null, DateOnly.MaxValue));
}
