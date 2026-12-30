namespace TaskBoard.Shared.Cards;

public static class DueDate
{
    /// <summary>A Card is Overdue from the day after its Due date, as the viewer counts days.</summary>
    public static bool IsOverdue(DateOnly due, DateTimeOffset now, TimeZoneInfo viewer) =>
        due < DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, viewer).DateTime);
}
