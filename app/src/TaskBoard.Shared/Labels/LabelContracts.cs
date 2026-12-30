using System.Text.Json.Serialization;

namespace TaskBoard.Shared.Labels;

/// <summary>The colours of the design.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<LabelColor>))]
public enum LabelColor
{
    Purple,
    Yellow,
    Blue,
    Pink,
    Teal,
}

public record LabelInfo(Guid Id, string Name, LabelColor Color);

public record AddLabelRequest(string Name, LabelColor Color);

public record RenameLabelRequest(string Name);
