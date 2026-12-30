using TaskBoard.Shared;

namespace TaskBoard.Client.Components;

internal static class LabelStyle
{
    /// <summary>The CSS classes that give a label its colour. The name is always shown too.</summary>
    public static string Class(LabelColor color) => $"label label-{color.ToString().ToLowerInvariant()}";
}
