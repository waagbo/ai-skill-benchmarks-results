# DataTable.Blazor

The Blazor version of `<data-table>`, for Blazor WebAssembly. It contains the web component.

```razor
@using DataTable.Blazor

<DataTable TRow="Product" Columns="columns" Rows="products" />

@code {
    private readonly DataTableColumn[] columns =
    [
        new("name", "Name"),
        new("price", "Price", DataTableColumnType.Number) { Decimals = 2 },
    ];

    private readonly Product[] products = [new("Desk lamp", 349)];

    public record Product(string Name, decimal Price);
}
```

`Field` is the name of the property in JSON: camel case (`Price` is `price`), or what `[JsonPropertyName]` says.
The documentation of the component describes every parameter.
