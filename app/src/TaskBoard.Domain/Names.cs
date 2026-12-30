using System.Diagnostics.CodeAnalysis;

namespace TaskBoard.Domain;

/// <summary>The rule for every required name or title: trimmed, not empty, within its limit.</summary>
public static class Names
{
    public static bool TryNormalize(string? input, int maxLength, [NotNullWhen(true)] out string? name)
    {
        name = input?.Trim();
        if (name is { Length: > 0 } && name.Length <= maxLength)
        {
            return true;
        }

        name = null;
        return false;
    }
}
