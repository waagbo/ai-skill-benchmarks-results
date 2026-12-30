namespace TaskBoard.Contracts;

public sealed record ListNameRequest(string Name);

[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter<ListDirection>))]
public enum ListDirection
{
    Left,
    Right,
}

/// <summary>Nullable so that a request without a direction is refused instead of meaning "left".</summary>
public sealed record MoveListRequest(ListDirection? Direction);
