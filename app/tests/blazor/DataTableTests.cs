using System.Text.Json;
using Bunit;
using DataTable.Blazor;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace Wrapper.Tests;

public sealed record Row(string Id, DateOnly Ordered);

public class DataTableTests : BunitContext
{
    private static readonly DataTableColumn[] Columns = [new("id", "Order")];
    private readonly BunitJSModuleInterop _module;

    public DataTableTests()
    {
        _module = JSInterop.SetupModule("./_content/DataTable.Blazor/data-table.blazor.js");
        _module.Mode = JSRuntimeMode.Loose;
    }

    /// <summary>What was handed to the element, one entry for each time.</summary>
    private List<Dictionary<string, object?>> Sent => [.. _module.Invocations["set"].Select(i => (Dictionary<string, object?>)i.Arguments[1]!)];

    [Fact]
    public void Hands_the_element_what_it_needs_to_draw_and_no_view_that_was_not_given()
    {
        Row[] rows = [new("A", new(2026, 3, 13))];

        Render<DataTable<Row>>(p => p.Add(x => x.Columns, Columns).Add(x => x.Rows, rows).AddUnmatched("class", "orders"));

        var sent = Assert.Single(Sent);
        Assert.Same(rows, sent["rows"]);
        Assert.Same(Columns, sent["columns"]);
        Assert.Equal(false, sent["load"]);
        Assert.DoesNotContain(sent.Keys, k => k is "search" or "filters" or "sort" or "page" or "pageSize");
    }

    [Fact]
    public void Sends_only_what_changed()
    {
        Row[] rows = [new("A", new(2026, 3, 13))];
        var table = Render<DataTable<Row>>(p => p.Add(x => x.Columns, Columns).Add(x => x.Rows, rows).Add(x => x.Search, "a"));

        // The same content in new objects, and the same rows.
        table.Render(p => p.Add(x => x.Columns, [new DataTableColumn("id", "Order")]).Add(x => x.Rows, rows).Add(x => x.Search, "a"));
        Assert.Single(Sent);

        table.Render(p => p.Add(x => x.Rows, [.. rows]).Add(x => x.Search, "b").Add(x => x.PageSize, DataTableView.All));
        Assert.Equal(["pageSize", "rows", "search"], Sent[1].Keys.Order());
        Assert.Equal("all", Sent[1]["pageSize"]);
    }

    [Fact]
    public async Task Tells_the_application_what_the_user_changed()
    {
        DataTableView? heard = null;
        var table = Render<DataTable<Row>>(p => p.Add(x => x.Columns, Columns).Add(x => x.OnViewChange, view => heard = view));
        // As the element sends it.
        var view = JsonSerializer.Deserialize<DataTableView>(
            """{"search":"a","filters":{"total":{"from":5000},"ordered":{"to":"2026-03-13"},"status":{"values":["New"]}},"sort":[{"field":"total","direction":"desc"}],"page":2,"pageSize":"all"}""",
            JsonSerializerOptions.Web)!;

        await table.Instance.ViewChanged(view);

        Assert.Equal("a", heard!.Search);
        Assert.Equal(5000, heard.Filters["total"].From!.Value.Number);
        Assert.Equal(new DateOnly(2026, 3, 13), heard.Filters["ordered"].To!.Value.Date);
        Assert.Equal(["New"], heard.Filters["status"].Values!);
        Assert.Equal(new DataTableSort("total", DataTableDirection.Descending), Assert.Single(heard.Sort));
        Assert.Equal((2, DataTableView.All), (heard.Page, heard.PageSize));
    }

    [Fact]
    public void Writes_a_view_the_way_the_element_and_the_server_read_it()
    {
        var view = new DataTableView
        {
            Filters = new Dictionary<string, DataTableFilter> { ["total"] = new() { From = 5 }, ["ordered"] = new() { To = new DateOnly(2026, 1, 2) } },
            Sort = [new("id")],
            PageSize = 50,
        };

        Assert.Equal(
            """{"search":"","filters":{"total":{"from":5},"ordered":{"to":"2026-01-02"}},"sort":[{"field":"id","direction":"asc"}],"page":1,"pageSize":50}""",
            JsonSerializer.Serialize(view, JsonSerializerOptions.Web));
    }

    [Fact]
    public async Task Loads_pages_and_cancels_the_ones_that_are_not_wanted()
    {
        CancellationToken token = default;
        var answer = new TaskCompletionSource<DataTablePage<Row>>();
        var table = Render<DataTable<Row>>(p => p.Add(x => x.Columns, Columns).Add(x => x.LoadRows, (_, cancel) =>
        {
            token = cancel;
            return answer.Task;
        }));
        Assert.Equal(true, Sent[0]["load"]);

        var loading = table.Instance.Load(1, new DataTableView());
        table.Instance.Cancel(1);

        Assert.True(token.IsCancellationRequested);
        answer.SetResult(new([], 7));
        Assert.Equal(7, (await loading).Total);
        // An answer that has come is past cancelling.
        table.Instance.Cancel(1);
    }

    [Fact]
    public async Task Lets_go_of_the_element_when_it_is_removed()
    {
        var table = Render<DataTable<Row>>(p => p.Add(x => x.Columns, Columns));

        await table.Instance.DisposeAsync();

        _module.VerifyInvoke("disconnect");
    }

    [Fact]
    public async Task Connects_nothing_when_it_is_removed_before_its_script_is_there()
    {
        // A runtime of the test's own: here the script comes when the test says so.
        var runtime = new SlowScript();
        Services.AddSingleton<IJSRuntime>(runtime);
        var table = Render<DataTable<Row>>(p => p.Add(x => x.Columns, Columns));

        await table.InvokeAsync(async () => await table.Instance.DisposeAsync());
        await table.InvokeAsync(() => runtime.Script.SetResult(runtime));

        Assert.Equal(["dispose"], runtime.Calls);
    }

    private sealed class SlowScript : IJSRuntime, IJSObjectReference
    {
        public TaskCompletionSource<IJSObjectReference> Script { get; } = new();

        /// <summary>What was asked of the script once it was there.</summary>
        public List<string> Calls { get; } = [];

        public async ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            if (identifier == "import") return (TValue)await Script.Task;
            Calls.Add(identifier);
            return default!;
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => InvokeAsync<TValue>(identifier, args);

        public ValueTask DisposeAsync()
        {
            Calls.Add("dispose");
            return ValueTask.CompletedTask;
        }
    }
}
