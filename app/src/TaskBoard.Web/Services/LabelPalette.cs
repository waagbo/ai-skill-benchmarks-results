using TaskBoard.Shared;

namespace TaskBoard.Web.Services;

/// <summary>Colours for board labels. Every chip also carries its name, never colour alone.</summary>
public static class LabelPalette
{
    public static (string Background, string Text, string Border) For(string colorKey) => colorKey switch
    {
        LabelColors.Content => ("#ede6f9", "#5a3d94", "#d8c8f2"),
        LabelColors.Design => ("#fdf2d5", "#815600", "#f2dfa9"),
        LabelColors.Development => ("#e2effb", "#16619b", "#c7e0f5"),
        LabelColors.Marketing => ("#fbe3ee", "#a3285c", "#f3c6db"),
        LabelColors.Research => ("#daf1ed", "#0b6a5d", "#bce5dd"),
        _ => ("#eceff3", "#45515e", "#d8dde4"),
    };
}
