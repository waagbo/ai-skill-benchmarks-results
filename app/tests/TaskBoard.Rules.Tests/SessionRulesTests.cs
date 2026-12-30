namespace TaskBoard.Rules.Tests;

public class SessionRulesTests
{
    private static readonly DateTimeOffset SignedIn = new(2026, 3, 2, 9, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("09:29:59", "09:00:00", false)]
    [InlineData("09:30:00", "09:00:00", true)]
    [InlineData("12:29:00", "12:00:00", false)]
    [InlineData("16:59:59", "16:59:00", false)]
    [InlineData("17:00:00", "16:59:00", true)]
    public void A_session_ends_after_30_idle_minutes_and_8_hours_after_sign_in(string now, string lastSeen, bool expired)
    {
        Assert.Equal(expired, SessionRules.HasExpired(SignedIn, At(lastSeen), At(now)));
    }

    private static DateTimeOffset At(string time) => new(SignedIn.Date + TimeSpan.Parse(time), TimeSpan.Zero);
}
