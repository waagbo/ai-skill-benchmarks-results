using System.Text.Json.Serialization;

namespace TaskBoard.Contracts;

/// <summary>Input limits, enforced by the server and mirrored in the client's inputs.</summary>
public static class Limits
{
    public const int BoardName = 100;
    public const int ListName = 100;
    public const int CardTitle = 200;
    public const int Description = 10_000;
    public const int ChecklistItem = 200;
    public const int ChecklistItems = 100;
    public const int LabelName = 50;
    public const int Comment = 2_000;
}

[JsonConverter(typeof(JsonStringEnumConverter<BoardRole>))]
public enum BoardRole
{
    Owner,
    Editor,
    Viewer,
}

[JsonConverter(typeof(JsonStringEnumConverter<LabelColor>))]
public enum LabelColor
{
    Purple,
    Amber,
    Blue,
    Pink,
    Teal,
}
