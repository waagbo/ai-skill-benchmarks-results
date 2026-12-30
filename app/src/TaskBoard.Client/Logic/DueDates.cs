using System.Globalization;

namespace TaskBoard.Client.Logic;

public static class DueDates
{
    /// <summary>A card is overdue from the day after its due date.</summary>
    public static bool IsOverdue(DateOnly? due, DateOnly today) => due < today;

    /// <summary>"30 Dec", with the year when the date is half a year or more away.</summary>
    public static string Format(DateOnly due, DateOnly today)
    {
        var far = Math.Abs(due.DayNumber - today.DayNumber) > 182;
        return due.ToString(far ? "d MMM yyyy" : "d MMM", CultureInfo.InvariantCulture);
    }
}
