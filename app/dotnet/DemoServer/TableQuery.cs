using System.Text.Json;

namespace DemoServer;

/// <summary>The query as &lt;data-table&gt; sends it. Everything is checked before it is used.</summary>
public sealed record TableQuery(
    string? Search,
    IReadOnlyList<QueryFilter?>? Filters,
    IReadOnlyList<QuerySort?>? Sort,
    int Page,
    JsonElement PageSize);

public sealed record QueryFilter(
    string? Field,
    string? Type,
    string? Text,
    IReadOnlyList<string?>? Values,
    JsonElement From,
    JsonElement To);

public sealed record QuerySort(string? Field, string? Direction);

public sealed class InvalidQueryException(string message) : Exception(message);
