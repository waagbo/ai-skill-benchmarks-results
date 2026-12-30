# Architecture

The repository holds a data table as one web component, with a package for React and a library for Blazor. A demo site shows the table with 10,000 generated orders. The table does search, filters, sorting and paging in the browser, or asks a server for one page at a time.

![Architecture](architecture/architecture.drawio.svg)

## Parts

- **Web component** (`packages/data-table`): `<data-table>`. It alone draws the table. It searches, filters, sorts and pages rows that are in the browser.
- **React package** (`packages/data-table-react`): `<DataTable>` for React 19. It gives its props to the web component.
- **Blazor library** (`blazor/DataTable.Blazor`): `<DataTable>` for Blazor, and the C# types of a query. It gives its parameters to the web component through JavaScript.
- **Documentation page** (`demo/web/docs`): how to install and use the table, the API and live examples.
- **HTML demo** (`demo/web/html`): the orders table without a framework.
- **React demo** (`demo/web/react`): the orders table through the React package.
- **Blazor demo** (`demo/Client`): the orders table through the Blazor library, in WebAssembly.
- **Demo server** (`demo/Server`): ASP.NET Core. It serves the pages and answers `POST /api/orders` with one page of orders.
- **Orders** (`data/orders.json`): 10,000 orders that `data/generate.mjs` writes.

`scripts/build.mjs` builds all parts in order, and writes the packages to `dist/packages`.

## Main flow

1. A page gives the web component its columns, and either all rows or a source. A source is a function that gets one page.
2. The user searches, filters, sorts or pages.
3. With rows, the web component calculates the page.
4. With a source, the web component calls it, and the demo page asks the demo server for the page.
5. The web component shows the rows, or that it loads, that it found nothing or that an error occurred.

## Rules

- The web component has no dependencies at runtime.
- The React package and the Blazor library use the web component, and do not draw a table.
- The browser and the server follow the same query rules. See [ADR 0001](adr/0001-sort-rules.md) and [ADR 0002](adr/0002-two-query-engines.md).
- A long page has only the visible rows in the document. See [ADR 0003](adr/0003-draw-only-visible-rows.md).
- The web component writes all data as text, never as HTML.

## Security

- **Access**: the demo has one role. Anyone who can reach the server can read the pages and the orders. The server listens on `localhost` only, unless `ASPNETCORE_URLS` sets a different address.
- **Audit rules**: none.
- **Audit log**: none.
- **Traceability**: none. The demo cannot change data.
