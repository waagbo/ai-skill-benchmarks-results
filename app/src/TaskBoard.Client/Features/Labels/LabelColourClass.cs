using TaskBoard.Rules;

namespace TaskBoard.Client.Features.Labels;

public static class LabelColourClass
{
    /// <summary>The class of <c>app.css</c> that gives an element this colour.</summary>
    public static string CssClass(this LabelColour colour) => $"tb-{colour.ToString().ToLowerInvariant()}";
}
