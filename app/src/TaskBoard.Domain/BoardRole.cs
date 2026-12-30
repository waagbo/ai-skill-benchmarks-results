using System.Text.Json.Serialization;

namespace TaskBoard.Domain;

/// <summary>Each Board has exactly one Owner; everyone else on it is an ordinary Member.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<BoardRole>))]
public enum BoardRole
{
    Member,
    Owner,
}
