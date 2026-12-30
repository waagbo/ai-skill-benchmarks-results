// The NuGet package as an app gets it: a new Blazor WebAssembly app that installs it.
import assert from 'node:assert/strict';
import { existsSync } from 'node:fs';
import { join } from 'node:path';
import { after, before, test } from 'node:test';
import { expect } from '@playwright/test';
import { createFolder, openSite, repository, run } from './fresh-app.mjs';

const globalPackages = run(repository, 'dotnet', ['nuget', 'locals', 'global-packages', '--list'])
  .replace(/^.*?global-packages:\s*/, '')
  .trim();

const app = createFolder({
  // The package under test comes from the build only, never from a cache of an earlier one.
  'nuget.config': `<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="build" value="${join(repository, 'dist/packages')}" />
    <add key="cache" value="${globalPackages}" />
    <add key="nuget" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="build"><package pattern="DataTable.Blazor" /></packageSource>
    <packageSource key="cache"><package pattern="*" /></packageSource>
    <packageSource key="nuget"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>`,
  'Consumer.csproj': `<Project Sdk="Microsoft.NET.Sdk.BlazorWebAssembly">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.AspNetCore.Components.WebAssembly" Version="10.0.16" />
    <PackageReference Include="DataTable.Blazor" Version="1.0.0" />
  </ItemGroup>
</Project>`,
  'Program.cs': `using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<Consumer.App>("#app");
await builder.Build().RunAsync();`,
  'wwwroot/index.html': `<!doctype html><html lang="en"><head><meta charset="utf-8"><title>Consumer</title><base href="/"></head>
<body><div id="app"></div><script src="_framework/blazor.webassembly.js"></script></body></html>`,
  'App.razor': `@using DataTable.Blazor
@using Microsoft.AspNetCore.Components.Web

<button @onclick="ChangeRows">rows</button>
<button @onclick='() => state = "loading"'>loading</button>
<button @onclick='() => state = "error"'>error</button>
<button @onclick="() => server = true">server</button>
<button @onclick="ReloadAsync">reload</button>
<button @onclick="() => pageSize = null">all</button>
<button @onclick="() => shown = false">remove</button>
<output id="query">@query</output>
<output id="calls">@calls</output>
<output id="cancelled">@cancelled</output>

@if (shown)
{
    <DataTable @ref="table" TRow="Product" class="mine" Label="Products" Columns="columns" Nested="nested"
               Rows="rows" Source="@(server ? LoadAsync : null)" PageSize="pageSize"
               Loading='state == "loading"' Error='state == "error"'
               OnRetry='() => state = "ready"' OnQueryChange="Changed" />
}

@code {
    private readonly IReadOnlyList<DataTableColumn> columns =
    [
        new() { Field = "name", Header = "Name" },
        new() { Field = "price", Header = "Price", Type = DataTableColumnType.Number, Decimals = 2 },
        new() { Field = "stock", Header = "Stock", Type = DataTableColumnType.Status,
                Choices = [new("in", DataTableColor.Green), new() { Value = "out", Label = "Sold out" }] },
        new() { Field = "since", Header = "Since", Type = DataTableColumnType.Date },
    ];
    private readonly DataTableNested nested = new()
    {
        Field = "parts", Label = "Parts", Columns = [new() { Field = "id", Header = "Part" }],
    };

    private DataTable<Product>? table;
    private List<Product> rows = [.. Enumerable.Range(1, 30).Select(i => new Product(
        i, "Product " + i, i, i % 2 == 0 ? "in" : "out", new DateOnly(2026, 1, i), i == 1 ? [new Part(7)] : []))];
    private int? pageSize = 10;
    private string state = "ready";
    private string query = "";
    private bool server;
    private bool shown = true;
    private int calls;
    private int cancelled;

    private void ChangeRows() => rows = [new Product(99, "New row", 9, "in", null, [])];

    private async Task ReloadAsync()
    {
        rows.Add(new Product(100, "Added to the same list", 1, "in", null, []));
        await table!.ReloadAsync();
    }

    private void Changed(DataTableQuery changed) =>
        query = $"page {changed.Page}, size {changed.PageSize}, sort {changed.Sort?.Field} {changed.Sort?.Direction}, "
            + $"filters {string.Join(' ', changed.Filters.Select(filter => filter.GetType().Name))}";

    private Task<DataTablePage<Product>> LoadAsync(DataTableQuery request, CancellationToken cancellation)
    {
        calls++;
        StateHasChanged();
        if (calls == 1) throw new InvalidOperationException("No connection");
        // A search never gets an answer, so only the table can end it.
        return request.Search == "slow"
            ? WaitAsync(cancellation)
            : Task.FromResult(new DataTablePage<Product>([new Product(1, "From the server", 1, "in", null, [])], 1));
    }

    private async Task<DataTablePage<Product>> WaitAsync(CancellationToken cancellation)
    {
        try
        {
            await Task.Delay(Timeout.Infinite, cancellation);
        }
        catch (OperationCanceledException)
        {
            cancelled++;
            StateHasChanged();
            throw;
        }

        throw new InvalidOperationException("Not reached");
    }

    private sealed record Part(int Id);

    private sealed record Product(int Id, string Name, decimal Price, string Stock, DateOnly? Since, IReadOnlyList<Part> Parts);
}`,
});

before(() => {
  run(app.folder, 'dotnet', ['publish', '-c', 'Release', '-o', 'published'], {
    NUGET_PACKAGES: join(app.folder, 'nuget'),
  });
});
after(() => app.remove());

test('brings the web component with it', () => {
  for (const file of ['data-table.js', 'interop.js']) {
    assert.ok(existsSync(join(app.folder, 'published/wwwroot/_content/DataTable.Blazor', file)), file);
  }
});

test('passes every parameter on to the table', async () => {
  const { page, problems, close } = await openSite(join(app.folder, 'published/wwwroot'));
  try {
    const rows = page.locator('[data-testid="row"][data-level="0"]');
    const info = page.getByTestId('page-info');
    await expect(info).toHaveText('1–10 of 30', { timeout: 30_000 });
    await expect(page.locator('data-table')).toHaveClass('mine');
    await expect(page.getByRole('table', { name: 'Products' })).toBeVisible();
    await expect(rows.first().getByTestId('cell')).toHaveText(['Product 1', '1.00', 'Sold out', '1 Jan 2026']);
    await page.getByTestId('open-button').click();
    await expect(page.locator('[data-testid="row"][data-level="1"]')).toHaveText('7');

    await page.locator('[data-testid="header"][data-field="price"]').click();
    await expect(page.locator('#query')).toHaveText('page 1, size 10, sort price Ascending, filters ');
    await page.locator('[data-field="since"] [data-testid="filter-button"]').click();
    await page.getByTestId('filter-from').fill('2026-01-02');
    await expect(page.locator('#query')).toContainText('filters DataTableDateFilter');
    await page.keyboard.press('Escape');
    await page.getByTestId('filter-clear').click();

    await page.getByRole('button', { name: 'all' }).click();
    await expect(info).toHaveText('1–30 of 30');

    await page.getByRole('button', { name: 'rows', exact: true }).click();
    await expect(rows).toHaveCount(1);
    await page.getByRole('button', { name: 'reload' }).click();
    await expect(rows).toHaveCount(2);

    await page.getByRole('button', { name: 'loading' }).click();
    await expect(page.getByTestId('table-loading')).toBeVisible();
    await page.getByRole('button', { name: 'error' }).click();
    await page.getByTestId('table-retry').click();
    await expect(rows).toHaveCount(2);
    assert.deepEqual(problems, []);

    await page.getByRole('button', { name: 'server' }).click();
    await expect(page.getByTestId('table-error')).toBeVisible();
    await page.getByTestId('table-retry').click();
    await expect(rows).toContainText('From the server');
    await expect(page.locator('#calls')).toHaveText('2');
    // The failed call of the source is reported to the console by Blazor.
    problems.length = 0;

    // A new search cancels the token of the one before it.
    await page.getByTestId('search').fill('slow');
    await expect(page.locator('#calls')).toHaveText('3');
    await page.getByTestId('search').fill('');
    await expect(page.locator('#cancelled')).toHaveText('1');
    await expect(rows).toContainText('From the server');

    // Removing the table while it waits is not an error.
    await page.getByTestId('search').fill('slow');
    await expect(page.locator('#calls')).toHaveText('5');
    await page.getByRole('button', { name: 'remove' }).click();
    await expect(page.locator('data-table')).toHaveCount(0);
    await page.waitForTimeout(500);
    assert.deepEqual(problems, []);
  } finally {
    await close();
  }
});
