using TaskBoard.Shared;

namespace TaskBoard.Client.Components;

public static class LabelColors
{
    public static string ToCss(this LabelColor color) => color switch
    {
        LabelColor.Purple => "label-purple",
        LabelColor.Amber => "label-amber",
        LabelColor.Blue => "label-blue",
        LabelColor.Pink => "label-pink",
        _ => "label-teal",
    };
}
