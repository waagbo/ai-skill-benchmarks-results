using TaskBoard.Shared;

namespace TaskBoard.Client.Services;

public static class LabelStyle
{
    public static string Css(LabelColor color) => $"label-{color.ToString().ToLowerInvariant()}";

    /// <summary>The name of a colour, so choosing one does not depend on seeing it.</summary>
    public static string Name(LabelColor color) => color == LabelColor.Amber ? "Orange" : color.ToString();
}
