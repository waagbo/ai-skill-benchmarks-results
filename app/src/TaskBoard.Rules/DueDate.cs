namespace TaskBoard.Rules;

public static class DueDate
{
    /// <summary>A Card has the whole of its Due date: it is Overdue from the day after.</summary>
    public static bool IsOverdue(DateOnly dueDate, DateOnly today) => today > dueDate;
}
