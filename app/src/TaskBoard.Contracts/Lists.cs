using System.Text.Json.Serialization;

namespace TaskBoard.Contracts.Lists;

/// <summary>The name of a List to add, or the new name of one.</summary>
public sealed record ListNameRequest(string? Name);

[JsonConverter(typeof(JsonStringEnumConverter<ListDirection>))]
public enum ListDirection
{
    Left,
    Right,
}

/// <summary>Moves a List one place. A List at that edge of the Board stays where it is.</summary>
public sealed record MoveListRequest(ListDirection Direction);
