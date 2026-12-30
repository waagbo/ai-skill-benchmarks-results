using System.Globalization;

namespace TaskBoard.Shared;

public static class DueDates
{
    public static bool IsOverdue(DateOnly? due, DateOnly today) => due < today;

    /// <summary>"30 Dec", with the year when it is not the current one.</summary>
    public static string Format(DateOnly due, DateOnly today) =>
        due.ToString(due.Year == today.Year ? "d MMM" : "d MMM yyyy", CultureInfo.InvariantCulture);
}
