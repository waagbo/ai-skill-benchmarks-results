using System.Globalization;

namespace TaskBoard.Client.Rules;

public static class DueDates
{
    public static bool IsOverdue(DateOnly due, DateOnly today) => due < today;

    public static string Format(DateOnly due, DateOnly today)
    {
        var far = due > today.AddMonths(11) || due < today.AddMonths(-11);
        return due.ToString(far ? "d MMM yyyy" : "d MMM", CultureInfo.InvariantCulture);
    }
}
