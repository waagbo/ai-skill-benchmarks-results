using System.Text.Json;
using System.Text.Json.Serialization;

namespace TaskBoard.Server;

/// <summary>
/// PostgreSQL cannot hold the NUL character in a text. A request body with one counts as a body that cannot be
/// read, so it gets 400 and does not reach the database.
/// </summary>
internal sealed class StorableStringConverter : JsonConverter<string>
{
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var text = reader.GetString();
        return text?.Contains('\0') == true ? throw new JsonException("A text cannot hold the NUL character.") : text;
    }

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value);

    // The converter is used for the keys of dictionaries too, such as the errors of a validation problem.
    public override string ReadAsPropertyName(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options) =>
        reader.GetString()!;

    public override void WriteAsPropertyName(Utf8JsonWriter writer, string value, JsonSerializerOptions options) =>
        writer.WritePropertyName(value);
}
