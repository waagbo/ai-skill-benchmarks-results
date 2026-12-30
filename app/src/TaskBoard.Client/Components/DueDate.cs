using System.Globalization;

namespace TaskBoard.Client.Components;

internal static class DueDate
{
    /// <summary>"30 Dec", with the year if the date is far from today.</summary>
    public static string Format(DateOnly date) => date.ToString(
        Math.Abs(date.DayNumber - Today.DayNumber) > 180 ? "d MMM yyyy" : "d MMM",
        CultureInfo.InvariantCulture);

    /// <summary>A card is overdue from the day after its due date, by the clock of the user.</summary>
    public static bool IsOverdue(DateOnly date) => date < Today;

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);
}
