using System.Globalization;

namespace TaskBoard.Shared;

public static class DueDates
{
    public static bool IsOverdue(DateOnly due, DateOnly today) => due < today;

    public static string Short(DateOnly date) => date.ToString("d MMM", CultureInfo.InvariantCulture);
}
