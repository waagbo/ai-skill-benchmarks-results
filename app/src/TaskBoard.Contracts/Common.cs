using System.Text.Json.Serialization;

namespace TaskBoard.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<BoardRole>))]
public enum BoardRole
{
    Member,
    Owner,
}

/// <summary>The label colours of the reference design. There are no custom colours.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<LabelColor>))]
public enum LabelColor
{
    Lavender,
    Peach,
    Blue,
    Pink,
    Teal,
}

public static class Limits
{
    public const int BoardName = 100;
    public const int ListName = 100;
    public const int CardTitle = 200;
    public const int Description = 10_000;
    public const int ChecklistText = 200;
    public const int ChecklistItems = 200;
    public const int LabelName = 40;
}

public static class ApiHeaders
{
    /// <summary>
    /// Every request that changes something must carry this header. A page on another site
    /// cannot add it without a CORS preflight, which the server does not answer.
    /// </summary>
    public const string Csrf = "X-TaskBoard-Request";
}

public sealed record ErrorDto(string Message);
