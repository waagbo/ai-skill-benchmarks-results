using System.Globalization;

namespace TaskBoard.Client.Services;

public static class DueDates
{
    /// <summary>A card is overdue from the day after its due date.</summary>
    public static bool IsOverdue(DateOnly due, DateOnly today) => due < today;

    /// <summary>Day and month, with the year only when the date is far enough away to be mistaken.</summary>
    public static string Short(DateOnly due, DateOnly today)
    {
        var far = Math.Abs(due.DayNumber - today.DayNumber) > 300;
        return due.ToString(far ? "d MMM yyyy" : "d MMM", CultureInfo.InvariantCulture);
    }
}
