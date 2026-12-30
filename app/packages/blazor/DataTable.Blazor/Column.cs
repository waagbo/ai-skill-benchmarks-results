using System.Text.Json.Serialization;

namespace DataTable.Blazor;

/// <summary>Decides how the values of a column are formatted.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ColumnType>))]
public enum ColumnType
{
    [JsonStringEnumMemberName("text")] Text,
    [JsonStringEnumMemberName("number")] Number,
    [JsonStringEnumMemberName("date")] Date,
    [JsonStringEnumMemberName("status")] Status,
}

/// <summary>A column. <paramref name="Field"/> is the name of a property of the row, as <c>nameof</c> gives it.</summary>
public sealed record Column(string Field, string Header, ColumnType Type = ColumnType.Text)
{
    /// <summary>For numbers.</summary>
    public int? Decimals { get; init; }

    /// <summary>For status columns, in their own order.</summary>
    public IReadOnlyList<Choice>? Choices { get; init; }
}

/// <summary>One of the fixed values of a status column. For an enum, the value is the member's name.</summary>
/// <param name="Color"><c>grey</c>, <c>purple</c>, <c>blue</c>, <c>green</c>, <c>orange</c> or any CSS colour.</param>
public sealed record Choice(string Value, string? Label = null, string? Color = null);
