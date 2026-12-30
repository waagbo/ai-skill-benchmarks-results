# Data table

`<data-table>`, a web component with search, sorting, column filters, paging, nested tables and two data sources, with a React 19 and a Blazor package around it. The specification is [TASK.md](TASK.md).

## Build and run

Needs Node.js 22 and the .NET 10 SDK.

```sh
npm ci
npm run build   # data, web component, both packages, demo site
npm start       # http://localhost:5090
```

The documentation is at `/`, the demos at `/demo/html`, `/demo/react` and `/demo/blazor`, each with `?source=browser` (default) or `?source=server`. The packages are written to `artifacts/`.

## Tests

```sh
npm run build
npx playwright install chromium   # once
npm test
```

Unit tests for the rules of search, filters and sorting, and browser tests of the demo site: the features on all six demo variants, browser and server giving the same rows, the states, keyboard and accessibility (axe), and the performance limits with a slowed processor.

## Layout

| Folder | Content |
| --- | --- |
| `packages/data-table` | The web component, TypeScript, no runtime dependencies |
| `packages/react` | `data-table-react`, a wrapper that contains the web component |
| `blazor/DataTable.Blazor` | `DataTable.Blazor`, a Razor class library that contains the web component |
| `demo/DemoSite` | ASP.NET Core: documentation, demo pages and `POST /api/orders` |
| `demo/DemoBlazor`, `demo/react` | The Blazor WebAssembly and React demos |

## Decisions

- Rows without a value come last when sorting, ascending and descending.
- Status sorts in process order (New, Packed, Shipped, Delivered, Returned).
- Text sorts in English alphabetical order, ignoring case: Å with A, Ö and Ø with O.
- The rules of search, filters and sorting exist twice, in `packages/data-table/src/query.ts` and `demo/DemoSite/OrderStore.cs`. Change both together; `tests/e2e/parity.spec.ts` compares them.
