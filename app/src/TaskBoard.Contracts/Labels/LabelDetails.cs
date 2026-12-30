using System.Text.Json.Serialization;

namespace TaskBoard.Contracts.Labels;

/// <summary>The five colours of the reference design. A label's colour is set when it is created.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<LabelColor>))]
public enum LabelColor
{
    Purple,
    Orange,
    Blue,
    Pink,
    Teal,
}

public sealed record LabelDetails(Guid Id, string Name, LabelColor Color);
