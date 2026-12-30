using System.Globalization;

namespace TaskBoard.Client.Services;

public static class DueDates
{
    /// <summary>Today where the user is: WebAssembly knows the time zone of the browser.</summary>
    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    public static bool IsOverdue(DateOnly due) => due < Today;

    /// <summary>"30 Dec", with the year only when the date is far enough away to be ambiguous without it.</summary>
    public static string Format(DateOnly date) =>
        date.ToString(
            Math.Abs(date.DayNumber - Today.DayNumber) > 300 ? "d MMM yyyy" : "d MMM",
            CultureInfo.InvariantCulture);
}
