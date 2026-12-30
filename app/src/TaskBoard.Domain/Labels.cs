using System.Text.Json.Serialization;

namespace TaskBoard.Domain;

/// <summary>The five colours of the reference design. There are no custom colours.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<LabelColour>))]
public enum LabelColour
{
    Purple,
    Amber,
    Blue,
    Pink,
    Teal,
}

public static class CardLabelOrder
{
    /// <summary>
    /// A Card's Labels in the order they are shown: by colour, then by name. It is the order on the reference
    /// board, which has Development before Content. The Board's own list of Labels is by name.
    /// </summary>
    public static IEnumerable<T> InCardOrder<T>(
        this IEnumerable<T> labels, Func<T, LabelColour> colour, Func<T, string> name) =>
        labels.OrderBy(label => Rank(colour(label))).ThenBy(name);

    private static int Rank(LabelColour colour) => colour switch
    {
        LabelColour.Amber => 0,
        LabelColour.Blue => 1,
        LabelColour.Purple => 2,
        LabelColour.Pink => 3,
        LabelColour.Teal => 4,
        _ => throw new ArgumentOutOfRangeException(nameof(colour), colour, null),
    };
}

public static class ReferenceLabels
{
    public static IReadOnlyList<(string Name, LabelColour Colour)> All { get; } =
    [
        ("Content", LabelColour.Purple),
        ("Design", LabelColour.Amber),
        ("Development", LabelColour.Blue),
        ("Marketing", LabelColour.Pink),
        ("Research", LabelColour.Teal),
    ];
}
