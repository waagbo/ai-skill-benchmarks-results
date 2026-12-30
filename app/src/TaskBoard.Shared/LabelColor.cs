using System.Text.Json.Serialization;

namespace TaskBoard.Shared;

/// <summary>The label colours of the reference design. There are no custom colours.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<LabelColor>))]
public enum LabelColor
{
    Purple,
    Orange,
    Blue,
    Pink,
    Teal,
}
