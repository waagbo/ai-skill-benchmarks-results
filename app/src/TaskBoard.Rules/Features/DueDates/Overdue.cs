namespace TaskBoard.Rules.DueDates;

public static class Overdue
{
    /// <param name="today">The viewer's local date.</param>
    public static bool Is(DateOnly? dueDate, DateOnly today) => dueDate < today;
}
