# Spec: Data table — V1

Status: implemented

`TASK.md` is the requirement, including its verification contract and performance limits. This spec does not repeat it. It adds what TASK.md leaves open and the changes the product owner asked for. The product owner's decisions below override TASK.md; otherwise TASK.md wins.

## Objective

A `<data-table>` web component without runtime dependencies, usable in plain HTML, React 19 and Blazor WebAssembly, with a demo site and a documentation page.

- **Developers** install it, give it columns and either rows or a data function, and get search, sorting, filters, paging and nested tables, in light and dark.
- **End users** work with large tables by mouse, keyboard or screen reader.

Success means that an automated check of the demo site passes, the table looks like `reference/`, and the React and NuGet packages work in a fresh project.

## Decisions from the product owner

| Topic | Decision |
| --- | --- |
| Scope | Everything in TASK.md is part of V1 |
| Text sorting | English collation: Å with A, Ö with O, "de Vries" among the D names |
| Empty values | Last, both ascending and descending |
| Status sorting | Order of the choices: New, Packed, Shipped, Delivered, Returned |
| Sorting by several columns | Shift and click adds a column to the sort order. The headings show which column comes first |
| Theme | Light and dark. Follows the operating system; an application can choose one. Colours can be changed with CSS custom properties |
| Search | Also finds an order by what is in its shipments and items. Rows do not open by themselves |
| State | The table stores nothing. An application can read and set the sort order, the filters and the page |
| Row id | `data-row-id` is the full `id`, for example `ORD-00002` |
| Design | The reference images are enough; no mockups |
| Way of working | Order and division of work are the agent's choice. Each step ends with a stop; the product owner starts the next |

## Assumptions

Accepted in review:

1. Numbers and dates look as in the reference (`19,974.00`, `13 Mar 2026`, always three-letter months such as `Sep`) whatever the browser language. The native date and number inputs follow the browser.
2. Built-in texts are English.
3. Target browsers are current Chrome, Edge, Firefox and Safari.
4. In server mode, nested rows arrive with their parent rows, so nested tables have no loading state of their own.
5. Rows have a fixed height. Long cell text is cut with an ellipsis, with the full text in a tooltip.
6. Open rows stay open (by row id) through sorting, filtering and paging. Each nested table remembers its own sort order.

Following from the changes, not yet reviewed:

7. Search looks at `text` columns at every level: order, customer, country, shipment, carrier, item and product. It does not look at status, dates or numbers.
8. A plain click while several columns are sorted leaves only the clicked column.
9. Adding a column to the sort order on screen needs a Shift key, so touch-only devices cannot do it. An application can still set it.
10. Reading and setting covers the main table. Open rows and the sort order of nested tables are not part of it.
11. There is no reference for the dark theme. Its colours are chosen to match the light one and to meet contrast requirements.

## Tech stack

| Part | Choice |
| --- | --- |
| Component | TypeScript strict, browser APIs only, open shadow root, CSS in the module |
| Bundling | esbuild, one ES module plus `.d.ts` |
| React | React 19 (peer dependency). The package includes the component, so it needs nothing else |
| Blazor | .NET 10 Razor class library. The component ships as a static web asset in the NuGet package |
| Demo site | ASP.NET Core on .NET 10, hosting the Blazor WebAssembly demo |
| Tests | Vitest, Playwright, axe-core, xUnit |

Versions are pinned by lockfiles. The build must not need the `wasm-tools` workload or any global tool.

## Commands

```bash
npm ci                 # install
npm run build          # data, type check, component, React package (.tgz), demos, NuGet package, .NET publish
npm start              # demo site on http://localhost:5090, without rebuilding
npm run typecheck
npm run lint
npm test               # Vitest and dotnet test
npm run test:e2e       # Playwright against the built site
npm run test:perf      # the performance limits
npm run test:packages  # install both packages in fresh projects and build them

npx playwright install chromium   # once, only for the browser tests
```

## Project structure

```
packages/table/            the web component: src/, test/
packages/react/            data-table-react
dotnet/DataTable.Blazor/   Razor class library
dotnet/DemoServer/         ASP.NET Core: routes, orders API
dotnet/DemoBlazor/         Blazor WebAssembly demo
dotnet/DemoServer.Tests/   xUnit
site/                      documentation page, plain HTML demo, React demo
e2e/                       Playwright: behaviour, accessibility, performance, parity
scripts/                   build scripts
data/generate.mjs          given, unchanged
dist/                      build output, not committed
```

`.gitignore` also covers `node_modules/`, `dist/`, `data/orders.json` and copied static assets.

## Code style

```ts
export interface SortKey<T> {
  value: (row: T) => string | null;
  direction: 'ascending' | 'descending';
}

const collator = new Intl.Collator('en');

/** Sorts a copy by each key in turn. Full ties keep their original order; empty values come last. */
export function sortRows<T>(rows: readonly T[], keys: readonly SortKey<T>[]): T[] {
  return [...rows].sort((a, b) => {
    for (const { value, direction } of keys) {
      const x = value(a);
      const y = value(b);
      const order =
        x === null || y === null
          ? Number(x === null) - Number(y === null)
          : collator.compare(x, y) * (direction === 'ascending' ? 1 : -1);
      if (order !== 0) return order;
    }
    return 0;
  });
}
```

- Files in `kebab-case`, types in `PascalCase`, values in `camelCase`, private class fields with `#`.
- Named exports, no `any`, no non-null assertions without a comment saying why.
- Data logic (search, filter, sort, page, format) is pure and separate from the DOM.
- Data reaches the DOM through `textContent` and attributes, never `innerHTML`. The orders contain `Fish <b>&</b> Chips`, which must show as written.
- Prettier and ESLint. In C#: nullable enabled, warnings as errors, `dotnet format`.

## Testing strategy

Tests are written before the code they cover.

| Level | Tool | Covers |
| --- | --- | --- |
| Unit | Vitest | Search, filters, sorting, paging, formatting, query reading and setting, virtual row positions |
| Server | xUnit | The same rules in C#, request validation |
| Parity | Playwright | A list of queries over all 10,000 orders, including several sort columns and searches that match shipments and items, gives the same ids in the same order in the browser and from the server |
| Behaviour | Playwright (Chromium) | Every feature and `data-testid`, all three demos, both sources, keyboard only, states, late server replies, both themes |
| Accessibility | axe-core | No violations in the table, open filter, open nested tables and each state, in light and dark |
| Performance | Playwright, 2× CPU throttling as a stand-in for an ordinary laptop | The four limits in TASK.md, also with several sort columns and a search that reads nested rows |
| Packages | Script | The `.tgz` and `.nupkg` work in fresh React and Blazor WebAssembly projects |
| Visual | Screenshots | Compared by eye with `reference/`; dark checked for legibility |

Screen reader support is checked through the accessibility tree and axe. No test with a real screen reader is possible here.

## Boundaries

**Always**
- Run type check, lint and tests before calling a task done.
- Keep the `data-testid` contract and addresses exactly as in TASK.md.
- Change search, filter or sort rules in TypeScript and C# together, with a parity case.
- Render data as text.

**Ask first**
- Changing the public API or a decision in this spec after approval.
- Any further deviation from TASK.md.

**Never**
- Add a runtime dependency to the component, or use a table or grid library, web component framework, component library or CSS framework.
- Build a second table in React or Blazor.
- Store anything from the component: no browser storage, cookies or changes to the address.
- Edit `TASK.md`, `reference/` or `data/generate.mjs`.
- Commit build output.
- Remove, skip or weaken a test or a limit to get a pass.

## Capability map

| Module id | Responsibility | Depends on |
| --- | --- | --- |
| `table-core` | The `<data-table>` element and both data sources | — |
| `demo-server` | ASP.NET Core site, orders data, query endpoint | `table-core` (query format) |
| `react-adapter` | `data-table-react` npm package | `table-core` |
| `blazor-adapter` | `DataTable.Blazor` NuGet package | `table-core` |
| `docs-demos` | Documentation page and the three demo pages | all of the above |

Build order: `table-core` → `demo-server` → `react-adapter`, `blazor-adapter` → `docs-demos`. A thin slice of the whole chain (build, start, one demo page showing rows) comes first, to find build problems early.

## Module: table-core

### API

```ts
interface Column {
  field: string;
  header: string;
  type?: 'text' | 'number' | 'date' | 'status';  // default 'text'
  decimals?: number;                             // number: fixed decimals; default as many as the value has, at most 3
  choices?: { value: string; label?: string; color?: string }[];  // required for status
}

interface NestedTable {
  field: string;          // property of a row that holds its child rows
  label: string;          // name of the nested table, e.g. 'Shipments'
  columns: Column[];
  nested?: NestedTable;   // two levels at most
}

type PageSize = 10 | 25 | 50 | 100 | 'all';

interface TableQuery {
  search: string;
  filters: (
    | { field: string; type: 'text'; text: string }
    | { field: string; type: 'choices'; values: string[] }
    | { field: string; type: 'range'; from: number | string | null; to: number | string | null }
  )[];
  sort: { field: string; direction: 'ascending' | 'descending' }[];  // first entry sorts first; empty = original order
  page: number;           // from 1
  pageSize: PageSize;
}

type DataSource = (query: TableQuery, options: { signal: AbortSignal }) => Promise<{ rows: object[]; total: number }>;
```

| Member (property / attribute) | Meaning |
| --- | --- |
| `columns` | Column definitions |
| `rows` | All rows (browser source). Not modified by the table. Dates are `YYYY-MM-DD` strings; a time after the date plays no part |
| `dataSource` | A `DataSource` (server source). When set, `rows` is ignored |
| `nested` | A `NestedTable`, or nothing |
| `rowKey` / `row-key` | Property that identifies a row, default `id` |
| `query` | Read: the whole `TableQuery`. Set: any part of it |
| `pageSize` / `page-size` | Short for `query.pageSize`, default `25` |
| `theme` / `theme` | `'auto'` (default), `'light'` or `'dark'` |
| `locale` / `locale` | Number and date formats; default as in the reference. Does not affect sorting |
| `label` / `label` | Accessible name of the table |
| `loading`, `error` | Lets the host show these states while it fetches rows itself |
| `reload()` | Asks the data source for the current page again |
| `data-table-query-change` | Event when the table changes the query; `detail` is the whole `TableQuery` |
| `data-table-retry` | Event when the user chooses to try again |

Properties set before the element is defined still take effect. Loading the module twice does not throw.

### Behaviour

**Search**
- A row matches if the text is part of one value in a `text` column of the row, or of any row nested under it. Case and surrounding spaces are ignored; accents are not folded (`ostberg` does not find `Östberg`).
- A match in a shipment or item shows the order. It does not open the row, and an opened nested table shows all its rows.

**Sorting**
- A click sorts by that column alone and moves it one step: ascending, descending, original order.
- Shift and click (or Shift with Enter or Space) keeps the other columns. It adds the column last, ascending; the next such click makes it descending in the same place; the one after removes it.
- With two or more sorted columns, each heading shows its number (1, 2, …) and tells it to screen readers. Every sorted heading has `aria-sort`, as the verification contract says.
- Nested tables sort the same way.
- "Original order" is the order of `rows`. Rows equal in all sorted columns keep it.

**Filters**
- A row without a value never matches a filter on that column. A range with only one end is open at the other; `from` above `to` matches nothing; unfinished input is ignored.
- Choices within one filter mean "any of". Different filters and the search mean "all of".
- Typing takes effect by itself, after at most 100 ms in the browser and about 250 ms before a server request.
- One filter is open at a time. Escape or a click outside closes it; Escape returns focus to its button. The panel is never clipped, also with no rows.
- Chips read as in the reference: `Status: Shipped, Delivered`, `Customer: “berg”`, `Total: 5,000.00 – 20,000.00`, and `from …` or `to …` for one end.
- "Clear all" shows when there is a search or a filter. It removes both and keeps the sort order and page size.

**Reading and setting the query**
- Setting keeps the parts that are not given. A new `search`, `filters`, `sort` or `pageSize` without a `page` shows page 1.
- A page past the end moves to the last page.
- It can be set before columns or rows arrive, so an application can restore what it saved.
- Entries for unknown columns, or of the wrong type for their column, are ignored.
- The search field, filters, chips, headings and paging show what was set.
- The event fires for changes made by the table (a user action, or a page moved into range), not for the application's own assignments.
- Nothing is stored by the table.

**Theme**
- `auto` follows the operating system, also when the setting changes while the page is open. `light` and `dark` override it.
- Colours, font, row height and maximum height are CSS custom properties (`--data-table-…`), with a few `::part()` names. A colour set by the application applies in both themes; `light-dark(…, …)` gives one for each.
- Light looks as in the reference. Both meet WCAG 2.2 AA contrast.

**Paging and states**
- `page-info` reads `1–25 of 10,000`, or `0–0 of 0`. Buttons that lead nowhere are disabled; if the focused one becomes disabled, focus moves to a usable neighbour.
- Old rows are removed as soon as the query changes; only the reply to the latest query is shown.
- After a search or filter change in server mode, the old total is not shown while loading. Page and sort changes keep it.
- A network failure, an error status, an unreadable reply or no reply within 15 seconds gives the error state. "Try again" repeats the current query.
- Before `rows` or `dataSource` is set, the table shows loading.

**Rendering**
- Pages of up to 100 rows are rendered completely. Larger pages render only the rows in and near view, keeping the focused row. Scroll position and column widths stay stable.
- The table scrolls inside itself with sticky headings. Narrow screens scroll sideways.

**Accessibility**
- Real `<table>` elements, native buttons and inputs, normal tab order (no grid navigation).
- `aria-sort` on sorted headings, `aria-expanded` on open buttons, names on every control and nested table, `aria-rowcount` and `aria-rowindex` when rows are left out.
- A live region announces the number of results and the three states.
- A status is always written out; the coloured dot is decoration.

**Done when** features 1–10 in TASK.md and the product owner's additions have passing tests, and the performance limits are met with 10,000 rows.

## Module: demo-server

- Serves the addresses in TASK.md on port 5090, and `orders.json` for `source=browser`.
- `POST /api/orders/query` takes a `TableQuery` and returns `{ rows, total }`. Unknown fields or invalid values give status 400.
- Searching and sorting follow the same rules as the component, with .NET's `en` comparison (globalization data must be on).

**Done when** the parity tests pass, and `npm ci && npm run build && npm start` works from a clean clone.

## Module: react-adapter

```tsx
import { DataTable } from 'data-table-react';

<DataTable columns={columns} rows={orders} nested={nested} label="Orders" />
```

Props mirror the element members (including `query` and `theme`), plus `onQueryChange`, `onRetry`, `className`, `style` and `ref`. A `query` prop is applied when its value changes; feeding `onQueryChange` back into it keeps the application's copy in step. Types are included. Importing the package without a DOM (server rendering) does not throw.

**Done when** the `.tgz` works in a fresh React 19 TypeScript project, and re-rendering the host neither reloads the table, changes the page nor closes open rows.

## Module: blazor-adapter

```razor
@using DataTable.Blazor

<DataTable TRow="Order" Columns="columns" Rows="orders" />
```

Parameters: `Columns`, `Rows`, `DataProvider` (C# delegate with a `CancellationToken`), `Nested`, `RowKey`, `Query` and `QueryChanged` (so `@bind-Query` works), `PageSize` (`int?`, `null` = all, default 25; a `Query` that sets its own counts instead), `Theme`, `Locale`, `Label`, `Loading`, `Error`, `OnRetry`, extra HTML attributes, and `ReloadAsync()`. The package loads its own script; the app adds no tag.

**Done when** the `.nupkg` works in a fresh Blazor WebAssembly app, and re-rendering does not send the rows to the browser again unless the `Rows` reference changes.

## Module: docs-demos

- `/`: sidebar and sections as in `reference/documentation.png` (getting started for all three, live example, columns, nested tables, rows from a server, colours and theme, API, demo links). It documents every public member of the element, React and Blazor, and shows how an application saves and restores the query.
- `/demo/{html,react,blazor}`: the same "Orders" table with the columns in TASK.md, `?source=browser` (default) or `server`. Demo data loading shows the loading and error states. The demos save nothing, so each visit starts as TASK.md says.
- All pages follow the operating system's light or dark setting.

**Done when** the three demos pass the same behaviour tests with both sources.

## Success criteria

- [x] `npm ci && npm run build && npm start` works with only Node 22 and the .NET 10 SDK, and leaves `git status` clean.
  - Evidence: Clean clone with empty npm and NuGet caches (Node 22.24, SDK 10.0.116, not a bare machine); `git status` empty afterwards.
- [x] All addresses, `data-testid` elements and the basic use in TASK.md match exactly.
  - Evidence: `e2e/contract.spec.ts`, `e2e/basic.spec.ts`, `e2e/demos.spec.ts`.
- [x] Features 1–11 work in all three demos; the two data sources give identical results.
  - Evidence: `e2e/contract.spec.ts` on three demos × two sources, `e2e/parity.spec.ts`, `e2e/documentation.spec.ts`.
- [x] Shift and click sorts by several columns, and the headings show their order.
  - Evidence: `e2e/sorting.spec.ts`, `e2e/contract.spec.ts`.
- [x] Searching `SHP-00002-1` finds `ORD-00002` only, without opening it.
  - Evidence: `e2e/search.spec.ts`, `e2e/demo-sources.spec.ts`, `e2e/contract.spec.ts`.
- [x] Light and dark follow the operating system, and `theme` overrides it.
  - Evidence: `e2e/theme.spec.ts`.
- [x] A query read from one table and set on a new one shows the same rows; the component writes nothing to storage.
  - Evidence: `e2e/query.spec.ts`, `e2e/contract.spec.ts`.
- [x] Limits met: 300 ms, 300 ms, 500 ms and 200 ms.
  - Evidence: `npm run test:perf`, three demos, 2× CPU throttling: new rows 18–96 ms, changing to all rows 12–28 ms, jumps 19–33 ms.
- [x] No axe violations; every action works by keyboard.
  - Evidence: `e2e/accessibility.spec.ts`, `e2e/keyboard.spec.ts`. No real screen reader was used.
- [x] Both packages work in fresh projects.
  - Evidence: `npm run test:packages`.
- [x] Search `berg` with status Shipped and Delivered and total 5000–20000 gives 246 rows; sorted by total descending, `ORD-06499` is first (as in `reference/table.png`).
  - Evidence: `e2e/demos.spec.ts`, all three demos.

## Out of scope (deferred)

Nothing from TASK.md. These are not asked for:

- Translating built-in texts
- Resizing, reordering or hiding columns
- Row selection, editing, export
- Loading nested rows on demand
- Publishing to the npm or NuGet registries

## Open questions

None.
