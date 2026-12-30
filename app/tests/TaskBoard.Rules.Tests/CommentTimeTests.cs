using TaskBoard.Shared.Rules;

namespace TaskBoard.Rules.Tests;

/// <summary>When a Comment was written, as the card dialog shows it.</summary>
public sealed class CommentTimeTests
{
    private static readonly TimeZoneInfo TwoHoursAhead =
        TimeZoneInfo.CreateCustomTimeZone("ahead", TimeSpan.FromHours(2), "Two hours ahead", "Two hours ahead");

    [Theory]
    // This year, in the reader's time zone and on a 24-hour clock.
    [InlineData("2026-12-28T12:05:00Z", "28 Dec, 14:05")]
    [InlineData("2026-03-01T06:00:59Z", "1 Mar, 08:00")]
    // An earlier year.
    [InlineData("2025-12-28T12:05:00Z", "28 Dec 2025, 14:05")]
    // The year is the one in the reader's time zone, where this is already 2026.
    [InlineData("2025-12-31T23:00:00Z", "1 Jan, 01:00")]
    public void A_Comment_shows_day_and_time_and_the_year_only_when_it_is_an_earlier_one(string written, string shown) =>
        Assert.Equal(
            shown,
            CommentTime.Show(DateTimeOffset.Parse(written), DateTimeOffset.Parse("2026-12-29T09:00:00Z"), TwoHoursAhead));

    [Fact]
    public void The_present_year_too_is_the_one_in_the_readers_time_zone() =>
        Assert.Equal(
            "31 Dec 2026, 14:00",
            CommentTime.Show(
                DateTimeOffset.Parse("2026-12-31T12:00:00Z"),
                DateTimeOffset.Parse("2026-12-31T22:30:00Z"),
                TwoHoursAhead));
}
