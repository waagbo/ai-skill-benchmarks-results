using System.Globalization;

namespace TaskBoard.Shared.Rules;

/// <summary>When a Comment was written, in words: "28 Dec, 14:05".</summary>
public static class CommentTime
{
    /// <summary>In the reader's time zone, with the year when it is an earlier one than now.</summary>
    public static string Show(DateTimeOffset writtenAt, DateTimeOffset now, TimeZoneInfo zone)
    {
        var written = TimeZoneInfo.ConvertTime(writtenAt, zone);
        var earlierYear = written.Year < TimeZoneInfo.ConvertTime(now, zone).Year;
        return written.ToString(earlierYear ? "d MMM yyyy, HH:mm" : "d MMM, HH:mm", CultureInfo.InvariantCulture);
    }
}
