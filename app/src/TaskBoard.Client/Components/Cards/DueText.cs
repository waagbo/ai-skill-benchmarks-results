using System.Globalization;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Client.Components.Cards;

/// <summary>How a Due date is said, by the date of the reader's browser.</summary>
public readonly record struct DueText(string Text, bool IsOverdue)
{
    public static DueText Of(DateOnly dueDate, string format)
    {
        var overdue = Overdue.Is(dueDate, DateOnly.FromDateTime(DateTime.Now));
        var day = dueDate.ToString(format, CultureInfo.InvariantCulture);
        return new(overdue ? $"{day} overdue" : day, overdue);
    }
}
