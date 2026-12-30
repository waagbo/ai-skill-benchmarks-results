using TaskBoard.Client.State;

namespace TaskBoard.UnitTests;

public sealed class CommentDatesTests
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.CreateCustomTimeZone("test", TimeSpan.FromHours(2), "test", "test");

    [Theory]
    [InlineData("2026-12-28T12:05:00Z", "28 Dec 2026, 14:05")]
    [InlineData("2026-12-31T23:09:59Z", "1 Jan 2027, 01:09")]
    [InlineData("2026-09-05T07:00:00Z", "5 Sep 2026, 09:00")]
    public void A_comment_shows_date_and_time_in_the_given_zone(string at, string shown) =>
        Assert.Equal(shown, CommentDates.Format(DateTimeOffset.Parse(at, System.Globalization.CultureInfo.InvariantCulture), Zone));
}
