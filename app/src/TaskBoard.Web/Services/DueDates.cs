namespace TaskBoard.Web.Services;

public static class DueDates
{
    public static bool IsOverdue(DateOnly due) => due < DateOnly.FromDateTime(DateTime.Now);

    /// <summary>"11 Jan", with the year only when the date is far enough away to be ambiguous.</summary>
    public static string Format(DateOnly due) =>
        due.ToString(Math.Abs(due.DayNumber - DateOnly.FromDateTime(DateTime.Now).DayNumber) > 180 ? "d MMM yyyy" : "d MMM");
}
