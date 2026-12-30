using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace DemoServer.Tests;

/// <summary>The rules of the query endpoint. The orders are those the build writes.</summary>
public sealed class QueryTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Plain = """{"search":"","filters":[],"sort":[],"page":1,"pageSize":25}""";

    private static string With(string name, string value)
    {
        var query = JsonNode.Parse(Plain)!.AsObject();
        query[name] = JsonNode.Parse(value);
        return query.ToJsonString();
    }

    private async Task<HttpResponseMessage> Post(string body) =>
        await factory.CreateClient().PostAsync(
            "/api/orders/query", new StringContent(body, Encoding.UTF8, "application/json"));

    private async Task<(int Total, List<JsonNode> Rows)> Query(string body)
    {
        var response = await Post(body);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
        return ((int)result["total"]!, [.. result["rows"]!.AsArray().Select(row => row!)]);
    }

    private static string[] Column(List<JsonNode> rows, string field) =>
        [.. rows.Select(row => (string?)row[field] ?? "")];

    [Fact]
    public async Task Gives_the_first_page_in_the_order_of_the_file_with_the_nested_rows()
    {
        var (total, rows) = await Query(Plain);

        Assert.Equal(10_000, total);
        Assert.Equal(25, rows.Count);
        Assert.Equal("ORD-00001", (string?)rows[0]["id"]);
        Assert.Equal("2026-07-18", (string?)rows[0]["ordered"]);
        Assert.Null(rows[0]["delivered"]);
        Assert.Equal("SHP-00002-1", (string?)rows[1]["shipments"]![0]!["id"]);
    }

    [Fact]
    public async Task Gives_the_246_orders_of_the_reference()
    {
        var (total, rows) = await Query("""
            {"search":" BERG ","page":1,"pageSize":25,
             "filters":[{"field":"status","type":"choices","values":["Shipped","Delivered"]},
                        {"field":"total","type":"range","from":5000,"to":20000}],
             "sort":[{"field":"total","direction":"descending"}]}
            """);

        Assert.Equal(246, total);
        Assert.Equal("ORD-06499", (string?)rows[0]["id"]);
    }

    [Fact]
    public async Task Finds_an_order_by_what_is_in_its_shipments_and_items()
    {
        var (total, rows) = await Query(With("search", "\"shp-00002-1\""));

        Assert.Equal(1, total);
        Assert.Equal("ORD-00002", (string?)rows[0]["id"]);
        Assert.Equal(1, (await Query(With("search", "\"ITM-00002-1-2\""))).Total);
        Assert.Equal(0, (await Query(With("search", "\"ostberg\""))).Total);
        Assert.Equal(0, (await Query(With("search", "\"2026-07\""))).Total);
    }

    [Fact]
    public async Task Sorts_by_English_collation_with_ties_in_the_order_of_the_file()
    {
        var (_, rows) = await Query("""
            {"search":"","filters":[],"page":1,"pageSize":"all",
             "sort":[{"field":"customer","direction":"ascending"}]}
            """);
        var names = Column(rows, "customer");
        var first = names.Select(name => name.Split(' ')[0]).Distinct().ToArray();

        Assert.Equal(["Aalto", "Åsgård", "Bakker", "Berg", "de", "Fish"], first[..6]);
        Assert.Equal(["Nordby", "Östberg", "Schäfer"], first.SkipWhile(name => name != "Nordby").Take(3));
        var ties = Column([.. rows.Where(row => (string?)row["customer"] == names[0])], "id");
        Assert.Equal(ties.Order(StringComparer.Ordinal), ties);
    }

    [Theory]
    [InlineData("ascending")]
    [InlineData("descending")]
    public async Task Puts_empty_values_last(string direction)
    {
        var (_, rows) = await Query($$"""
            {"search":"","filters":[],"page":1,"pageSize":"all",
             "sort":[{"field":"delivered","direction":"{{direction}}"}]}
            """);
        var delivered = Column(rows, "delivered");
        var given = delivered.TakeWhile(value => value != "").ToArray();

        Assert.All(delivered.Skip(given.Length), value => Assert.Equal("", value));
        Assert.Equal(direction == "ascending" ? given.Order() : given.OrderDescending(), given);
    }

    [Fact]
    public async Task Sorts_statuses_by_the_order_of_the_choices_then_by_the_next_column()
    {
        var (_, rows) = await Query("""
            {"search":"","filters":[],"page":1,"pageSize":"all",
             "sort":[{"field":"status","direction":"ascending"},{"field":"total","direction":"descending"}]}
            """);

        Assert.Equal(["New", "Packed", "Shipped", "Delivered", "Returned"], Column(rows, "status").Distinct());
        var totals = rows.Where(row => (string?)row["status"] == "New").Select(row => (double)row["total"]!).ToArray();
        Assert.Equal(totals.OrderDescending(), totals);
    }

    [Fact]
    public async Task Pages_and_leaves_a_page_past_the_end_empty()
    {
        var (_, rows) = await Query(With("page", "400"));
        var (total, none) = await Query(With("page", "999"));

        Assert.Equal("ORD-10000", (string?)rows[^1]["id"]);
        Assert.Equal(10_000, total);
        Assert.Empty(none);
    }

    [Fact]
    public void Reads_the_dates_of_a_range_the_same_under_every_culture_of_the_server()
    {
        var orders = factory.Services.GetRequiredService<OrderQuery>();
        var march = JsonSerializer.Deserialize<TableQuery>(
            With("filters", """[{"field":"ordered","type":"range","from":"2026-03-01","to":"2026-03-31"}]"""),
            JsonSerializerOptions.Web)!;
        var expected = orders.Run(march).Total;
        var culture = CultureInfo.CurrentCulture;
        try
        {
            // Its calendar counts the years differently.
            CultureInfo.CurrentCulture = new CultureInfo("th-TH");
            Assert.Equal(expected, orders.Run(march).Total);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
        Assert.NotEqual(0, expected);
    }

    [Theory]
    [InlineData("search", "null")]
    [InlineData("page", "0")]
    [InlineData("page", "1.5")]
    [InlineData("pageSize", "30")]
    [InlineData("pageSize", "\"25\"")]
    [InlineData("sort", """[{"field":"nothing","direction":"ascending"}]""")]
    [InlineData("sort", """[{"field":"id","direction":"up"}]""")]
    [InlineData("sort", "[null]")]
    [InlineData("filters", "null")]
    [InlineData("filters", "[null]")]
    [InlineData("filters", """[{"field":"nothing","type":"text","text":"a"}]""")]
    [InlineData("filters", """[{"field":"total","type":"text","text":"a"}]""")]
    [InlineData("filters", """[{"field":"id","type":"text"}]""")]
    [InlineData("filters", """[{"field":"status","type":"choices","values":["Lost"]}]""")]
    [InlineData("filters", """[{"field":"total","type":"range","from":"5","to":null}]""")]
    [InlineData("filters", """[{"field":"ordered","type":"range","from":"2026-13-01","to":null}]""")]
    public async Task Refuses_unknown_fields_and_invalid_values(string name, string value)
    {
        var response = await Post(With(name, value));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Refuses_a_body_that_is_not_a_query()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await Post("{")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post("{}")).StatusCode);
    }
}
