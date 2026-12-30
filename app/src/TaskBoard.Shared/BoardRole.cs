using System.Text.Json.Serialization;

namespace TaskBoard.Shared;

/// <summary>What a member may do on one board.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<BoardRole>))]
public enum BoardRole
{
    /// <summary>Manages the members and can delete the board, besides everything a member can do.</summary>
    Owner,

    /// <summary>Everything else.</summary>
    Member,
}
