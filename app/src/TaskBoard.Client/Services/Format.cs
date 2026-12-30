using System.Globalization;
using TaskBoard.Shared;

namespace TaskBoard.Client.Services;

public static class Format
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    /// <summary>"27 Dec", with the year only when the date is far enough away to be ambiguous.</summary>
    public static string Date(DateOnly date) =>
        date.ToString(Math.Abs(date.DayNumber - Today.DayNumber) < 183 ? "d MMM" : "d MMM yyyy", CultureInfo.InvariantCulture);

    public static bool IsOverdue(DateOnly due) => due < Today;

    public static string Initials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => "?",
            1 => parts[0][..1].ToUpperInvariant(),
            _ => string.Concat(parts[0][..1], parts[^1][..1]).ToUpperInvariant(),
        };
    }

    /// <summary>The same person gets the same avatar colour everywhere.</summary>
    public static string AvatarClass(string name) => $"avatar-{name.Sum(c => c) % 5}";

    public static string LabelClass(LabelColor color) => $"label-{color.ToString().ToLowerInvariant()}";
}
