using System.Globalization;

namespace TaskBoard.Shared.Rules;

/// <summary>A Due date in words, with its year.</summary>
public static class DueDateText
{
    public static string Of(DateOnly date) => date.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
}
