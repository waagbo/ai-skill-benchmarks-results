using System.Globalization;
using TaskBoard.Shared;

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
            _ => string.Concat(parts[0].AsSpan(0, 1), parts[^1].AsSpan(0, 1)).ToUpperInvariant(),
        };
    }

    private const int AvatarColours = 6;

    /// <summary>The same person gets the same colour everywhere.</summary>
    public static string AvatarClass(string name) =>
        $"avatar-{name.Aggregate(0, (sum, c) => sum + c) % AvatarColours}";

    public static string LabelClass(LabelColor color) => $"label-{color.ToString().ToLowerInvariant()}";

    /// <summary>"30 Dec", with the year only when the date is far enough away to be mistaken.</summary>
    public static string ShortDate(DateOnly date)
    {
        var days = date.DayNumber - DateOnly.FromDateTime(DateTime.Today).DayNumber;
        return date.ToString(Math.Abs(days) < 180 ? "d MMM" : "d MMM yyyy", CultureInfo.InvariantCulture);
    }

    public static bool IsOverdue(DateOnly date) => date < DateOnly.FromDateTime(DateTime.Today);
}
