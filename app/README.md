# Data table

`<data-table>`: a web component with search, sorting, column filters, paging and two or more levels of nested
tables, with a React 19 package and a Blazor (.NET 10) package on top of it. The task is in `TASK.md`.

## Build and run

Needs Node.js 22 and the .NET 10 SDK.

```sh
npm ci
npm run build
npm start          # http://localhost:5090
```

`/` is the documentation (installation and the whole API, with live examples). `/demo/html`, `/demo/react` and
`/demo/blazor` show the same 10,000 orders; add `?source=server` to let the server sort, filter and page.

The build puts the packages in `artifacts/packages` and the published demo site in `artifacts/site`.

## Layout

| Path | Content |
| --- | --- |
| `packages/data-table` | The web component (`data-table-element`), TypeScript without runtime dependencies |
| `packages/data-table-react` | The React component (`data-table-react`) |
| `blazor/DataTable.Blazor` | The Razor class library (`DataTable.Blazor`) |
| `demo/site` | The ASP.NET Core demo site, its server-side query and the documentation |
| `demo/react`, `demo/blazor` | The React and Blazor demos |
| `tests` | Unit tests and browser tests |

## Tests

```sh
npm run test:unit
npm run test:e2e   # after npm run build
```

The browser tests use the installed Google Chrome. To use Playwright's Chromium instead, run
`npx playwright install chromium` and set `PW_CHANNEL=` (empty). The speed tests run the browser at a quarter of
this machine's speed; `PERF_THROTTLE=1` turns that off.

## Things to know

- `source` and `rows` are two ways in: the server does the work, or the table does.
- A server has to follow the same rules as the table to give the same rows. They are listed in the
  documentation under "Rows from a server", and `demo/site/OrderQuery.cs` implements them in C#.
- Sorting uses the Unicode collation, so the ASP.NET server needs ICU (`InvariantGlobalization` off).
- Formats and texts are English. There is no locale setting yet.
