using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace DataTable.Blazor;

/// <summary>
/// The &lt;data-table&gt; web component. The table does its work in the browser; this hands the
/// element what changed and tells the application what the user did.
/// </summary>
public partial class DataTable<TRow> : ComponentBase, IAsyncDisposable
{
    private const string Module = "./_content/DataTable.Blazor/data-table.blazor.js";

    [Parameter, EditorRequired]
    public IReadOnlyList<DataTableColumn> Columns { get; set; } = [];

    /// <summary>All rows. They are sent again when this is another collection, not when it is changed in place.</summary>
    [Parameter]
    public IEnumerable<TRow>? Rows { get; set; }

    [Parameter]
    public DataTableNested? Nested { get; set; }

    /// <summary>Rows from a server, one page at a time. Another delegate loads anew.</summary>
    [Parameter]
    public Func<DataTableView, CancellationToken, Task<DataTablePage<TRow>>>? LoadRows { get; set; }

    [Parameter]
    public bool Loading { get; set; }

    [Parameter]
    public bool Error { get; set; }

    /// <summary>Names the table for screen readers.</summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>For example <c>da-DK</c>.</summary>
    [Parameter]
    public string? Locale { get; set; }

    /// <summary><c>light</c> or <c>dark</c>. Without it the table follows the operating system.</summary>
    [Parameter]
    public string? Theme { get; set; }

    // The view: each is set when its value changes. Left null, the table keeps its own.

    [Parameter]
    public string? Search { get; set; }

    [Parameter]
    public IReadOnlyDictionary<string, DataTableFilter>? Filters { get; set; }

    [Parameter]
    public IReadOnlyList<DataTableSort>? Sort { get; set; }

    [Parameter]
    public int? Page { get; set; }

    /// <summary>10, 25, 50, 100 or <see cref="DataTableView.All"/>.</summary>
    [Parameter]
    public int? PageSize { get; set; }

    /// <summary>The user changed the search, a filter, the sort order, the page or rows per page.</summary>
    [Parameter]
    public EventCallback<DataTableView> OnViewChange { get; set; }

    /// <summary>"Try again" after <see cref="Error"/>.</summary>
    [Parameter]
    public EventCallback OnRetry { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    private readonly Dictionary<string, object?> _sent = [];
    private readonly Dictionary<int, CancellationTokenSource> _requests = [];
    private readonly SemaphoreSlim _sending = new(1, 1);
    private ElementReference _element;
    private DotNetObjectReference<DataTable<TRow>>? _self;
    private Task<IJSObjectReference>? _module;
    private bool _disposed;

    /// <summary>What the table shows now.</summary>
    public async ValueTask<DataTableView> GetViewAsync()
    {
        var module = await (_module ?? throw new InvalidOperationException("The table is not drawn yet."));
        return await module.InvokeAsync<DataTableView>("view", _element);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _self = DotNetObjectReference.Create(this);
            _module = Connect(_self);
        }
        var module = await _module!;
        // Renders may overlap while the module loads: send one set of changes at a time, in order.
        await _sending.WaitAsync();
        try
        {
            if (_disposed) return;
            var changes = Changes();
            if (changes.Count > 0) await module.InvokeVoidAsync("set", _element, changes);
        }
        finally
        {
            _sending.Release();
        }
    }

    private async Task<IJSObjectReference> Connect(DotNetObjectReference<DataTable<TRow>> self)
    {
        var module = await JS.InvokeAsync<IJSObjectReference>("import", Module);
        // Removed while the script loaded: there is no element to connect to any more.
        if (_disposed) await module.DisposeAsync();
        else await module.InvokeVoidAsync("connect", _element, self);
        return module;
    }

    /// <summary>The parameters that are not what they were the last time.</summary>
    private Dictionary<string, object?> Changes()
    {
        var changes = new Dictionary<string, object?>();

        // By content: a parent may build the same columns anew each time it renders.
        void ByContent(string name, object? value, bool optional = false)
        {
            if (value is null && optional) return;
            var json = JsonSerializer.Serialize(value, JsonSerializerOptions.Web);
            if (_sent.TryGetValue(name, out var last) && (string?)last == json) return;
            _sent[name] = json;
            changes[name] = value;
        }

        ByContent("label", Label);
        ByContent("locale", Locale);
        ByContent("theme", Theme);
        ByContent("columns", Columns);
        ByContent("nested", Nested);
        ByContent("loading", Loading);
        ByContent("error", Error);
        // Rows can be many: by reference.
        if (!_sent.TryGetValue("rows", out var rows) || !ReferenceEquals(rows, Rows))
        {
            _sent["rows"] = Rows;
            changes["rows"] = Rows;
        }
        ByContent("search", Search, optional: true);
        ByContent("filters", Filters, optional: true);
        ByContent("sort", Sort, optional: true);
        ByContent("pageSize", PageSize is { } size ? size == DataTableView.All ? "all" : (object)size : null, optional: true);
        ByContent("page", Page, optional: true);
        if (!_sent.TryGetValue("load", out var load) || !Equals(load, LoadRows))
        {
            _sent["load"] = LoadRows;
            changes["load"] = LoadRows is not null;
        }
        return changes;
    }

    /// <summary>Called by the element.</summary>
    [JSInvokable]
    public Task ViewChanged(DataTableView view) => InvokeAsync(() => OnViewChange.InvokeAsync(view));

    /// <summary>Called by the element.</summary>
    [JSInvokable]
    public Task Retried() => InvokeAsync(() => OnRetry.InvokeAsync());

    /// <summary>Called by the element.</summary>
    [JSInvokable]
    public async Task<DataTablePage<TRow>> Load(int request, DataTableView view)
    {
        var load = LoadRows ?? throw new InvalidOperationException("LoadRows is not set.");
        using var cancel = new CancellationTokenSource();
        _requests[request] = cancel;
        try
        {
            return await load(view, cancel.Token);
        }
        finally
        {
            _requests.Remove(request);
        }
    }

    /// <summary>Called by the element when an answer is not wanted any more.</summary>
    [JSInvokable]
    public void Cancel(int request)
    {
        if (_requests.TryGetValue(request, out var cancel)) cancel.Cancel();
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        foreach (var request in _requests.Values) request.Cancel();
        if (_module is { IsCompletedSuccessfully: true })
        {
            try
            {
                await _module.Result.InvokeVoidAsync("disconnect", _element);
                await _module.Result.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                // Blazor Server: the page is gone, and the element with it.
            }
        }
        _self?.Dispose();
        GC.SuppressFinalize(this);
    }
}
