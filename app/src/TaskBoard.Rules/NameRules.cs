using System.Diagnostics.CodeAnalysis;

namespace TaskBoard.Rules;

/// <summary>Names and titles of boards, lists, cards, labels and checklist items.</summary>
public static class NameRules
{
    public static bool IsValid([NotNullWhen(true)] string? name) => !string.IsNullOrWhiteSpace(name);
}
