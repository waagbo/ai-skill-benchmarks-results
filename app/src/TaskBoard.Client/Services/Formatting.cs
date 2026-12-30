using System.Globalization;

namespace TaskBoard.Client.Services;

public static class Formatting
{
    public static string Initials(string name) =>
        string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(p => char.ToUpperInvariant(p[0])));

    /// <summary>A stable avatar colour for a person.</summary>
    public static string AvatarColor(string name) => $"avatar-{Initials(name).Sum(c => c) % 5}";

    public static string ShortDate(DateOnly date, DateOnly today) =>
        date.ToString(Math.Abs(date.DayNumber - today.DayNumber) < 300 ? "d MMM" : "d MMM yyyy", CultureInfo.InvariantCulture);
}
