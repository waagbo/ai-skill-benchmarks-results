using TaskBoard.Shared.Cards;

namespace TaskBoard.Shared.Tests;

public class DueDateTests
{
    private static readonly DateOnly Due = new(2026, 12, 30);

    private static TimeZoneInfo Offset(int hours) =>
        TimeZoneInfo.CreateCustomTimeZone($"UTC{hours:+0;-0;+0}", TimeSpan.FromHours(hours), null, null);

    [Theory]
    [InlineData("2026-12-29T12:00:00Z", 0, false)]
    [InlineData("2026-12-30T00:00:00Z", 0, false)]
    [InlineData("2026-12-30T23:59:59Z", 0, false)]
    [InlineData("2026-12-31T00:00:00Z", 0, true)]
    [InlineData("2027-01-15T12:00:00Z", 0, true)]
    // The same instants seen from elsewhere: it is the viewer's day that counts.
    [InlineData("2026-12-30T22:00:00Z", 2, true)]
    [InlineData("2026-12-30T21:59:59Z", 2, false)]
    [InlineData("2026-12-31T04:59:59Z", -5, false)]
    [InlineData("2026-12-31T05:00:00Z", -5, true)]
    public void A_Card_is_Overdue_from_the_day_after_its_Due_date_in_the_viewers_time_zone(
        string now, int hoursFromUtc, bool overdue) =>
        Assert.Equal(overdue, DueDate.IsOverdue(Due, DateTimeOffset.Parse(now, System.Globalization.CultureInfo.InvariantCulture), Offset(hoursFromUtc)));
}
