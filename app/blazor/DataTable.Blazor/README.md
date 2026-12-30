# DataTable.Blazor

`<DataTable>` for Blazor. It renders the `<data-table>` web component, which is part of this package.

```razor
@using DataTable.Blazor

<DataTable TRow="Product" Label="Products" Columns="columns" Rows="products" />

@code {
    private readonly IReadOnlyList<DataTableColumn> columns =
    [
        new() { Field = "name", Header = "Name" },
        new() { Field = "price", Header = "Price", Type = DataTableColumnType.Number },
    ];
    private readonly List<Product> products = [new("Desk lamp", 349)];

    private sealed record Product(string Name, decimal Price);
}
```

`Field` is the name of the property in camel case, as JSON writes it.
The documentation page of the demo site describes the whole API.
