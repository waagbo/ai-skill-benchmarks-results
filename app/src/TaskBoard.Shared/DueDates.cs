using System.Globalization;

namespace TaskBoard.Shared;

public static class DueDates
{
    /// <param name="today">The date where the person looking is.</param>
    public static bool IsOverdue(DateOnly? dueDate, DateOnly today) => dueDate < today;

    public static string Format(DateOnly dueDate) => dueDate.ToString("d MMM", CultureInfo.InvariantCulture);
}
