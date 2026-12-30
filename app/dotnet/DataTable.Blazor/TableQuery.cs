using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataTable.Blazor;

/// <summary>What the table shows: the search, the filters, the sort order and the page.</summary>
public sealed record TableQuery
{
    public string Search { get; init; } = "";

    public IReadOnlyList<Filter> Filters { get; init; } = [];

    /// <summary>The first entry sorts first. Empty: the original order.</summary>
    public IReadOnlyList<SortEntry> Sort { get; init; } = [];

    /// <summary>From 1.</summary>
    public int Page { get; init; } = 1;

    private readonly int? pageSize = 25;

    /// <summary>
    /// 10, 25, 50 or 100; null for all rows. A query that doesn't set it, such as <c>new()</c>, leaves it to the
    /// PageSize parameter of the table.
    /// </summary>
    [JsonConverter(typeof(PageSizeConverter))]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public int? PageSize
    {
        get => pageSize;
        init => (pageSize, SetsPageSize) = (value, true);
    }

    internal bool SetsPageSize { get; private init; }

    // Written out, so that whether the page size was set makes no difference to what is equal.
    public bool Equals(TableQuery? other) =>
        other is not null && Search == other.Search && Filters.Equals(other.Filters) && Sort.Equals(other.Sort)
        && Page == other.Page && PageSize == other.PageSize;

    public override int GetHashCode() => HashCode.Combine(Search, Filters, Sort, Page, PageSize);
}

[JsonConverter(typeof(JsonStringEnumConverter<SortDirection>))]
public enum SortDirection
{
    [JsonStringEnumMemberName("ascending")] Ascending,
    [JsonStringEnumMemberName("descending")] Descending,
}

public sealed record SortEntry(string Field, SortDirection Direction);

/// <summary>A filter of one column: <see cref="TextFilter"/>, <see cref="ChoicesFilter"/> or <see cref="RangeFilter"/>.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(TextFilter), "text")]
[JsonDerivedType(typeof(ChoicesFilter), "choices")]
[JsonDerivedType(typeof(RangeFilter), "range")]
public abstract record Filter(string Field);

public sealed record TextFilter(string Field, string Text) : Filter(Field);

public sealed record ChoicesFilter(string Field, IReadOnlyList<string> Values) : Filter(Field);

/// <summary>A range that includes both ends; a missing end leaves it open.</summary>
public sealed record RangeFilter(string Field, Bound? From, Bound? To) : Filter(Field);

/// <summary>One end of a range: a number, or a date.</summary>
[JsonConverter(typeof(BoundConverter))]
public readonly record struct Bound
{
    private Bound(double? number, string? date) => (Number, Date) = (number, date);

    public double? Number { get; }

    /// <summary>A date as YYYY-MM-DD.</summary>
    public string? Date { get; }

    public static implicit operator Bound(double number) => new(number, null);

    public static implicit operator Bound(decimal number) => new((double)number, null);

    public static implicit operator Bound(DateOnly date) =>
        new(null, date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

    /// <summary>The date of the value; the time of day plays no part.</summary>
    public static implicit operator Bound(DateTime date) => DateOnly.FromDateTime(date);

    public static implicit operator Bound(string date) => new(null, date);
}

/// <summary>Rows of one page, and the number of rows that match the search and the filters.</summary>
public sealed record TableResult<TRow>(IReadOnlyList<TRow> Rows, int Total);

/// <summary>Gets one page of rows. The token is cancelled when the table no longer wants it.</summary>
public delegate Task<TableResult<TRow>> TableDataProvider<TRow>(TableQuery query, CancellationToken cancellationToken);

internal sealed class PageSizeConverter : JsonConverter<int?>
{
    public override bool HandleNull => true;

    public override int? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.Number ? reader.GetInt32() : null;

    public override void Write(Utf8JsonWriter writer, int? value, JsonSerializerOptions options)
    {
        if (value is { } size) writer.WriteNumberValue(size);
        else writer.WriteStringValue("all");
    }
}

internal sealed class BoundConverter : JsonConverter<Bound>
{
    public override Bound Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.Number ? reader.GetDouble() : reader.GetString()!;

    public override void Write(Utf8JsonWriter writer, Bound value, JsonSerializerOptions options)
    {
        if (value.Number is { } number) writer.WriteNumberValue(number);
        else writer.WriteStringValue(value.Date);
    }
}
