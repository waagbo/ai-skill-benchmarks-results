using System.Globalization;

namespace TaskBoard.Client.State;

public static class DueDates
{
    public static bool IsOverdue(DateOnly due, DateOnly today) => due < today;

    public static string Format(DateOnly due) => due.ToString("d MMM", CultureInfo.InvariantCulture);
}
