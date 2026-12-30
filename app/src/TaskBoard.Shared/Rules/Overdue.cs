namespace TaskBoard.Shared.Rules;

public static class Overdue
{
    /// <summary>A Card is Overdue from the day after its Due date; one without a Due date never is.</summary>
    public static bool Is(DateOnly? dueDate, DateOnly today) => dueDate < today;
}
