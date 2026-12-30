using System.Globalization;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Services;

/// <summary>How card data is worded and coloured.</summary>
public static class CardView
{
    public static string CssClass(LabelColor color) => $"label-{color.ToString().ToLowerInvariant()}";

    /// <summary>"30 Dec", with the year when the date is far enough off to be ambiguous without it.</summary>
    public static string Date(DateOnly date, DateOnly today) => date.ToString(
        Math.Abs(date.DayNumber - today.DayNumber) > 180 ? "d MMM yyyy" : "d MMM",
        CultureInfo.InvariantCulture);

    /// <summary>A card is overdue from the day after its due date.</summary>
    public static bool IsOverdue(DateOnly due, DateOnly today) => due < today;

    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);
}
