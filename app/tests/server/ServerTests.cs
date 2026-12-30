using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DataTable.Demo.Tests;

public class ServerTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private Task<HttpResponseMessage> Post(string body) =>
        factory.CreateClient().PostAsync("/api/orders/query", new StringContent(body, Encoding.UTF8, "application/json"));

    [Fact]
    public async Task Answers_with_a_page_that_brings_its_shipments_and_items()
    {
        var response = await Post("""{"search":"","filters":{},"sort":[{"field":"id","direction":"asc"}],"page":1,"pageSize":10}""");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(10000, page.GetProperty("total").GetInt32());
        Assert.Equal(10, page.GetProperty("rows").GetArrayLength());
        var second = page.GetProperty("rows")[1];
        Assert.Equal("ORD-00002", second.GetProperty("id").GetString());
        Assert.Equal("Board game", second.GetProperty("shipments")[0].GetProperty("items")[0].GetProperty("product").GetString());
    }

    [Fact]
    public async Task Gives_all_orders_as_they_are_in_the_file()
    {
        var orders = await factory.CreateClient().GetByteArrayAsync("/api/orders");

        Assert.Equal(await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "orders.json")), orders);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("""{"nope":1}""")]
    [InlineData("""{"search":1}""")]
    [InlineData("""{"search":null}""")]
    [InlineData("""{"search":"\ud800"}""")]
    [InlineData("""{"filters":[]}""")]
    [InlineData("""{"filters":{"nope":{"text":"a"}}}""")]
    [InlineData("""{"filters":{"customer":"a"}}""")]
    [InlineData("""{"filters":{"customer":{"text":5}}}""")]
    [InlineData("""{"filters":{"customer":{"from":1}}}""")]
    [InlineData("""{"filters":{"customer":{"text":"a"},"customer":{"text":"b"}}}""")]
    [InlineData("""{"filters":{"status":{"values":"New"}}}""")]
    [InlineData("""{"filters":{"status":{"values":["Lost"]}}}""")]
    [InlineData("""{"filters":{"status":{"values":[1]}}}""")]
    [InlineData("""{"filters":{"total":{"from":"5"}}}""")]
    [InlineData("""{"filters":{"total":{"from":1e999}}}""")]
    [InlineData("""{"filters":{"total":{"text":"5"}}}""")]
    [InlineData("""{"filters":{"ordered":{"from":"2026-02-30"}}}""")]
    [InlineData("""{"filters":{"ordered":{"to":"yesterday"}}}""")]
    [InlineData("""{"filters":{"ordered":{"to":20260101}}}""")]
    [InlineData("""{"sort":{}}""")]
    [InlineData("""{"sort":["total"]}""")]
    [InlineData("""{"sort":[{"field":"nope","direction":"asc"}]}""")]
    [InlineData("""{"sort":[{"field":"total","direction":"up"}]}""")]
    [InlineData("""{"sort":[{"field":"total"}]}""")]
    [InlineData("""{"sort":[{"field":"total","direction":"asc"},{"field":"total","direction":"desc"}]}""")]
    [InlineData("""{"page":-1}""")]
    [InlineData("""{"page":0}""")]
    [InlineData("""{"page":1.5}""")]
    [InlineData("""{"page":"1"}""")]
    [InlineData("""{"page":1e20}""")]
    [InlineData("""{"pageSize":11}""")]
    [InlineData("""{"pageSize":-10}""")]
    [InlineData("""{"pageSize":"10"}""")]
    [InlineData("""{"pageSize":"ALL"}""")]
    public async Task Refuses_bad_input_with_a_short_message(string body)
    {
        var response = await Post(body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var answer = await response.Content.ReadFromJsonAsync<JsonElement>();
        var message = answer.GetProperty("error").GetString()!;
        Assert.InRange(message.Length, 1, 80);
        Assert.DoesNotContain("Exception", message);
        Assert.Single(answer.EnumerateObject());
    }

    [Theory]
    [InlineData(200, HttpStatusCode.OK)]
    [InlineData(201, HttpStatusCode.BadRequest)]
    public async Task Takes_search_and_text_filters_of_at_most_200_characters(int length, HttpStatusCode status)
    {
        var text = new string('a', length);

        Assert.Equal(status, (await Post($$$"""{"search":"{{{text}}}"}""")).StatusCode);
        Assert.Equal(status, (await Post("{\"filters\":{\"customer\":{\"text\":\"" + text + "\"}}}")).StatusCode);
    }

    [Fact]
    public async Task Refuses_a_body_that_is_far_too_long()
    {
        var response = await Post("{\"search\":\"" + new string(' ', 100_000) + "\"}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("Content-Length: 40000000", "", "400")]
    [InlineData("Transfer-Encoding: chunked", "no size\r\n", "400")]
    public async Task Refuses_a_request_that_is_broken_on_the_wire(string header, string body, string status)
    {
        // A real server on a port of its own: the test server does not read the wire.
        using var real = new WebApplicationFactory<Program>();
        real.UseKestrel(0);
        real.StartServer();
        var address = new Uri(real.ClientOptions.BaseAddress.ToString());
        using var socket = new System.Net.Sockets.TcpClient();
        await socket.ConnectAsync("127.0.0.1", address.Port);
        await using var stream = socket.GetStream();
        await stream.WriteAsync(Encoding.ASCII.GetBytes($"POST /api/orders/query HTTP/1.1\r\nHost: localhost\r\nContent-Type: application/json\r\n{header}\r\nConnection: close\r\n\r\n{body}"));

        using var reader = new StreamReader(stream);
        var answer = await reader.ReadToEndAsync().WaitAsync(TimeSpan.FromSeconds(20));

        Assert.StartsWith($"HTTP/1.1 {status}", answer);
        Assert.DoesNotContain("Exception", answer);
    }

    [Theory]
    [InlineData("/api/orders")]
    [InlineData("/demo/html")]
    [InlineData("/nowhere")]
    public async Task Sends_headers_that_protect_the_reader(string path)
    {
        var response = await factory.CreateClient().GetAsync(path);

        string Header(string name) => string.Join(",", response.Headers.TryGetValues(name, out var values) ? values : []);
        Assert.Equal("nosniff", Header("X-Content-Type-Options"));
        Assert.Equal("no-referrer", Header("Referrer-Policy"));
        Assert.Equal("DENY", Header("X-Frame-Options"));
        Assert.Contains("default-src 'self'", Header("Content-Security-Policy"));
        Assert.DoesNotContain("unsafe-inline", Header("Content-Security-Policy"));
        Assert.Contains("frame-ancestors 'none'", Header("Content-Security-Policy"));
    }
}
