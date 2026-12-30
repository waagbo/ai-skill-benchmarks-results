using TaskBoard.Rules.DueDates;

namespace TaskBoard.UnitTests.Features.DueDates;

public class OverdueTests
{
    private static readonly DateOnly Due = new(2026, 12, 31);

    [Theory]
    [InlineData("2026-12-30", false)]
    [InlineData("2026-12-31", false)]
    [InlineData("2027-01-01", true)]
    public void A_card_is_overdue_from_the_day_after_its_due_date(string today, bool overdue) =>
        Assert.Equal(overdue, Overdue.Is(Due, DateOnly.ParseExact(today, "yyyy-MM-dd")));

    [Fact]
    public void A_card_without_a_due_date_is_never_overdue() => Assert.False(Overdue.Is(null, Due));
}
