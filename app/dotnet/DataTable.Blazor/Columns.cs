using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataTable.Blazor;

[JsonConverter(typeof(JsonStringEnumConverter<ColumnType>))]
public enum ColumnType
{
    [JsonStringEnumMemberName("text")] Text,
    [JsonStringEnumMemberName("number")] Number,
    [JsonStringEnumMemberName("date")] Date,
    [JsonStringEnumMemberName("status")] Status,
}

/// <summary>Light or dark; <see cref="Auto"/> follows the operating system.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<TableTheme>))]
public enum TableTheme
{
    [JsonStringEnumMemberName("auto")] Auto,
    [JsonStringEnumMemberName("light")] Light,
    [JsonStringEnumMemberName("dark")] Dark,
}

public sealed record Choice(string Value)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Label { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Color { get; init; }
}

/// <summary>A column. <paramref name="Field"/> is the name of the property as it is in JSON, e.g. "id" for Id.</summary>
public sealed record Column(string Field, string Header)
{
    public ColumnType Type { get; init; } = ColumnType.Text;

    /// <summary>Numbers: fixed decimals. Default: as many as the value has, at most 3.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Decimals { get; init; }

    /// <summary>Required for status columns.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<Choice>? Choices { get; init; }
}

/// <summary>A table inside each row, fed by the property <paramref name="Field"/> of the row.</summary>
public sealed record NestedTable(string Field, string Label, IReadOnlyList<Column> Columns)
{
    /// <summary>Two levels at most.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public NestedTable? Nested { get; init; }
}

/// <summary>
/// Sends enum values of the rows by name, to match the values of the choices. An enum with a converter of its own
/// keeps to it.
/// </summary>
internal sealed class EnumNames : JsonConverterFactory
{
    private static readonly JsonStringEnumConverter Names = new();

    public override bool CanConvert(Type typeToConvert) =>
        typeToConvert.IsEnum && !typeToConvert.IsDefined(typeof(JsonConverterAttribute), inherit: false);

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
        Names.CreateConverter(typeToConvert, options);
}
