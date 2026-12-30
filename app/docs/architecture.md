# Architecture

One web component, `<data-table>`, does all the table work in the browser. The React and Blazor packages hand it properties and pass its events on. A demo server shows it with 10,000 orders.

![Architecture](architecture/architecture.drawio.svg)

## Parts

- **Table component** (`packages/data-table`): searches, filters, sorts, pages, draws the rows and loads pages from a server.
- **React package** (`packages/data-table-react`): `data-table-react`, the props of `DataTable`. It carries a copy of the component.
- **Blazor package** (`blazor/DataTable.Blazor`): `DataTable.Blazor`. It sends changed parameters to the component.
- **Demo pages** (`demo/react`, `demo/blazor`, `demo/server/wwwroot`): the documentation and the three demos.
- **Demo server** (`demo/server`): serves the site, and checks, searches, filters, sorts and pages the orders.
- **Orders** (`data`): `data/generate.mjs` writes them, the server reads them once into memory.

## Main flow

1. A demo page gives the component the columns, and either all rows or a `loadRows` function.
2. When the user changes the view, the component computes the page, or calls `loadRows`.
3. For server rows, `loadRows` posts the view to `/api/orders/query`.
4. The demo server checks the view and answers with one page and the total.
5. The component draws the page, and sends `view-change` to the application.

## Rules

- Only the component draws the table. The packages do not build it a second time.
- The component has no runtime dependencies. See [ADR 0001](adr/0001-tech-stack.md).
- `query.ts` and `OrderStore.cs` must give the same rows in the same order. `tests/shared/query-cases.json` holds both to it.
- A page of up to 100 rows is in the document as a whole. For a longer page, only the rows near view are.
- `npm run build` copies the component into the Blazor package and the demo site. These copies are not committed.

## Security

- **Access**: there are no roles. Anyone who reaches the demo can read all orders. `npm start` listens on `localhost` only.
- **Identity**: none, there is no sign-in.
- **Sensitive data**: none, the orders are generated.
- **Secrets**: none.
- **Input and output**: the server refuses bad input with status 400, which includes a body over 16 KB. The component puts application text into the page as text only. The server sends a content security policy and other protective headers.
- **Audit rules**: none, the system only reads data.
- **Audit log**: none.
- **Traceability**: none, no data changes.
