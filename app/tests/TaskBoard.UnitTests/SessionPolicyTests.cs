using TaskBoard.Web.Domain;

namespace TaskBoard.UnitTests;

public sealed class SessionPolicyTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(1, 0, false)]
    [InlineData(20, 7.9, false)]
    [InlineData(8, 8, true)]
    [InlineData(24, 0, true)]
    [InlineData(23.9, 0, false)]
    public void Ends_after_8_idle_hours_or_24_hours_in_total(double hoursOld, double hoursIdle, bool expired) =>
        Assert.Equal(expired, SessionPolicy.IsExpired(Now.AddHours(-hoursOld), Now.AddHours(-hoursIdle), Now));
}
