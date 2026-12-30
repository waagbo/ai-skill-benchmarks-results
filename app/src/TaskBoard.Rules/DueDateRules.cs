namespace TaskBoard.Rules;

public static class DueDateRules
{
    /// <summary>From the day after the due date. <paramref name="today"/> is the viewer's local date.</summary>
    public static bool IsOverdue(DateOnly? dueDate, DateOnly today) => today > dueDate;
}
