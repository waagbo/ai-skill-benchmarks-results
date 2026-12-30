namespace TaskBoard.Domain;

public static class DueDates
{
    /// <summary>A Card is Overdue from the day after its Due Date.</summary>
    /// <param name="today">The viewer's date.</param>
    public static bool IsOverdue(DateOnly? dueDate, DateOnly today) => dueDate < today;
}
