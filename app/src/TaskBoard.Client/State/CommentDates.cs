using System.Globalization;

namespace TaskBoard.Client.State;

public static class CommentDates
{
    /// <summary>When a comment was written, as the given clock shows it: <c>28 Dec 2026, 14:05</c>.</summary>
    public static string Format(DateTimeOffset at, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTime(at, zone).ToString("d MMM yyyy, HH:mm", CultureInfo.InvariantCulture);
}
