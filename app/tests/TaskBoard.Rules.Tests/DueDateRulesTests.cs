namespace TaskBoard.Rules.Tests;

public class DueDateRulesTests
{
    private static readonly DateOnly DueDate = new(2026, 12, 31);

    [Theory]
    [InlineData("2027-01-01")]
    [InlineData("2027-03-15")]
    public void A_card_is_overdue_from_the_day_after_its_due_date(string today) =>
        Assert.True(DueDateRules.IsOverdue(DueDate, DateOnly.Parse(today)));

    [Theory]
    [InlineData("2026-12-31")]
    [InlineData("2026-12-30")]
    public void A_card_is_not_overdue_on_or_before_its_due_date(string today) =>
        Assert.False(DueDateRules.IsOverdue(DueDate, DateOnly.Parse(today)));

    [Fact]
    public void A_card_without_a_due_date_is_never_overdue() =>
        Assert.False(DueDateRules.IsOverdue(null, new DateOnly(2027, 1, 1)));
}
