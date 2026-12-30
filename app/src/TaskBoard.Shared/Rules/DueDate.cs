namespace TaskBoard.Shared.Rules;

public static class DueDate
{
    /// <summary>From the day after the due date. <paramref name="today"/> is the viewer's local date.</summary>
    public static bool IsOverdue(DateOnly? due, DateOnly today) => due < today;
}
