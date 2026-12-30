using System.Globalization;

namespace TaskBoard.Contracts;

public static class DueDates
{
    /// <param name="today">Today in the browser's time zone.</param>
    public static bool IsOverdue(DateOnly? due, DateOnly today) => due < today;

    /// <summary>"30 Dec". The interface is in English.</summary>
    public static string Format(DateOnly due) => due.ToString("d MMM", CultureInfo.InvariantCulture);
}
