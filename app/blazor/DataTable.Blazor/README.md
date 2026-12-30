# DataTable.Blazor

A table with search, sorting, column filters, paging and nested tables, for Blazor on .NET 10.

```razor
@using DataTable.Blazor

<DataTable TRow="Product" Columns="columns" Rows="products" />

@code {
    private record Product(string Id, string Name, decimal Price);

    private readonly DataTableColumn[] columns =
    [
        new("name", "Name"),
        new("price", "Price", DataTableColumnType.Number) { Decimals = 2 },
    ];

    private readonly Product[] products = [new("1", "Desk lamp", 349), new("2", "Notebook", 49)];
}
```

`Field` is the name of the property in the JSON of a row, so `Price` is `price`.
The package carries the web component it is built on. No script tag is needed.

For rows from a server, pass `Source` instead of `Rows`:

```csharp
private async Task<DataTableResult<Product>> LoadProducts(DataTableQuery query, CancellationToken cancellationToken)
{
    var response = await Http.PostAsJsonAsync("api/products", query, cancellationToken);
    response.EnsureSuccessStatusCode();
    return (await response.Content.ReadFromJsonAsync<DataTableResult<Product>>(cancellationToken))!;
}
```
