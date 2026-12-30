using TaskBoard.Shared.Rules;

namespace TaskBoard.Rules.Tests;

public sealed class OverdueTests
{
    private static readonly DateOnly Today = new(2027, 1, 1);

    [Fact]
    public void A_Card_due_yesterday_is_Overdue() =>
        Assert.True(Overdue.Is(new DateOnly(2026, 12, 31), Today));

    [Fact]
    public void A_Card_due_today_is_not_Overdue() =>
        Assert.False(Overdue.Is(new DateOnly(2027, 1, 1), Today));

    [Fact]
    public void A_Card_due_tomorrow_is_not_Overdue() =>
        Assert.False(Overdue.Is(new DateOnly(2027, 1, 2), Today));

    [Fact]
    public void A_Card_without_a_Due_date_is_not_Overdue() =>
        Assert.False(Overdue.Is(null, Today));
}
