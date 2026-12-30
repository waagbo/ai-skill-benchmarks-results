using System.Text.Json;
using System.Text.Json.Nodes;

namespace DataTable.Demo.Tests;

/// <summary>The cases of tests/shared/query-cases.json, which the component's own engine passes too.</summary>
public class QueryCasesTests
{
    private static readonly JsonElement Shared = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "query-cases.json"))).RootElement;

    private static readonly OrderStore Small = new(Shared.GetProperty("rows").Deserialize<Order[]>(JsonSerializerOptions.Web)!);

    private static readonly Lazy<OrderStore> Demo = new(() => OrderStore.Load(Path.Combine(AppContext.BaseDirectory, "orders.json")));

    public static TheoryData<string> Cases => Names("cases");

    public static TheoryData<string> DemoCases => Names("demoCases");

    private static TheoryData<string> Names(string list) => [.. Shared.GetProperty(list).EnumerateArray().Select(c => c.GetProperty("name").GetString()!)];

    private static JsonElement Case(string list, string name) => Shared.GetProperty(list).EnumerateArray().Single(c => c.GetProperty("name").GetString() == name);

    private static OrderPage Run(OrderStore store, JsonElement @case)
    {
        var query = JsonNode.Parse(@case.GetProperty("query").GetRawText())!.AsObject();
        query["pageSize"] = "all";
        return store.Query(OrderQuery.Parse(query.ToJsonString()));
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Gives_the_same_rows_in_the_same_order_as_the_component(string name)
    {
        var @case = Case("cases", name);

        var page = Run(Small, @case);

        Assert.Equal(@case.GetProperty("ids").EnumerateArray().Select(i => i.GetString()), page.Rows.Select(r => r.Id));
    }

    [Theory]
    [MemberData(nameof(DemoCases))]
    public void Finds_the_known_rows_of_the_demo_orders(string name)
    {
        var @case = Case("demoCases", name);

        var page = Run(Demo.Value, @case);

        Assert.Equal(@case.GetProperty("total").GetInt32(), page.Total);
        if (@case.TryGetProperty("first", out var first))
        {
            var expected = first.EnumerateArray().Select(i => i.GetString()).ToList();
            Assert.Equal(expected, page.Rows.Take(expected.Count).Select(r => r.Id));
        }
    }

    [Theory]
    [InlineData("Ångström", "angstrom")]
    [InlineData("Ørsted ÆØ", "orsted æo")]
    [InlineData("İstanbul ΟΔΟΣ", "istanbul οδοσ")]
    [InlineData("a\uFFFEé", "a\uFFFEe")]
    public void Builds_sort_keys_by_the_same_rule_as_the_component(string text, string key) => Assert.Equal(key, TextRule.SortKey(text));

    [Theory]
    [InlineData(1, 10, "ORD-1,ORD-2,ORD-3,ORD-4,ORD-5,ORD-6")]
    [InlineData(2, 10, "")]
    [InlineData(int.MaxValue, 100, "")]
    public void Gives_one_page_and_nothing_past_the_end(int page, int size, string ids)
    {
        var result = Small.Query(OrderQuery.Parse($$"""{"page":{{page}},"pageSize":{{size}}}"""));

        Assert.Equal(6, result.Total);
        Assert.Equal(ids, string.Join(",", result.Rows.Select(r => r.Id)));
    }
}
