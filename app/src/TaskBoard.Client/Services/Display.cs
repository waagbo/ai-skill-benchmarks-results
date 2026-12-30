using System.Globalization;

namespace TaskBoard.Client.Services;

public static class Display
{
    public static string Initials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => "?",
            1 => parts[0][..1].ToUpperInvariant(),
            _ => (parts[0][..1] + parts[^1][..1]).ToUpperInvariant(),
        };
    }

    public static bool IsOverdue(DateOnly due) => due < DateOnly.FromDateTime(DateTime.Today);

    /// <summary>"11 Jan", with the year only when it could be mistaken for another one.</summary>
    public static string ShortDate(DateOnly date)
    {
        var far = Math.Abs(date.DayNumber - DateOnly.FromDateTime(DateTime.Today).DayNumber) > 180;
        return date.ToString(far ? "d MMM yyyy" : "d MMM", CultureInfo.InvariantCulture);
    }
}
