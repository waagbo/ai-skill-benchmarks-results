using TaskBoard.Domain;

namespace TaskBoard.Domain.Tests;

public sealed class DueDatesTests
{
    private static readonly DateOnly Today = new(2027, 1, 1);

    [Fact]
    public void A_card_due_before_today_is_overdue() =>
        Assert.True(DueDates.IsOverdue(new DateOnly(2026, 12, 31), Today));

    [Theory]
    [InlineData("2027-01-01")]
    [InlineData("2027-01-02")]
    public void A_card_due_today_or_later_is_not_overdue(string dueDate) =>
        Assert.False(DueDates.IsOverdue(DateOnly.Parse(dueDate, System.Globalization.CultureInfo.InvariantCulture), Today));

    [Fact]
    public void A_card_without_a_due_date_is_not_overdue() =>
        Assert.False(DueDates.IsOverdue(null, Today));
}
