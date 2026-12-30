using System.Globalization;

namespace TaskBoard.Client.Services;

public static class Display
{
    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    /// <summary>"30 Dec", with the year added for dates far enough away to be ambiguous.</summary>
    public static string ShortDate(DateOnly date) => date.ToString(
        Math.Abs(date.DayNumber - Today.DayNumber) > 180 ? "d MMM yyyy" : "d MMM",
        CultureInfo.InvariantCulture);

    public static string Initials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => "?",
            1 => parts[0][..1].ToUpperInvariant(),
            _ => $"{parts[0][0]}{parts[^1][0]}".ToUpperInvariant(),
        };
    }
}
