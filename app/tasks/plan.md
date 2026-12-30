# Implementation Plan: Data table V1

Source spec: SPEC.md

## Overview

A `<data-table>` web component without runtime dependencies, a React 19 package, a Blazor NuGet package, an ASP.NET Core demo site and a documentation page. 27 tasks in five phases. `TASK.md` and `SPEC.md` hold the requirements; this file holds the order, the design choices and how each task is checked. The checklist is `tasks/todo.md`.

## Architecture decisions

- **npm workspaces.** One lockfile. `scripts/build.mjs` runs the whole build in order: data, type check, component, React package, demos, NuGet package, .NET publish.
- **Pure model, thin view.** `packages/table/src/model/` holds query, search, filters, sorting, paging, formatting and row positions, with no DOM. `src/view/` draws it. The element only connects them.
- **One query object.** Every user action and every `query` assignment goes through the same merge function, so both data sources and both adapters see the same rules.
- **Fast enough by design.** The browser source caches lower-cased search text and a sort rank per column, so sorting again compares integers. Large pages render only rows near the view, using a height per row that allows for open nested tables.
- **Filter panels use the Popover API.** They sit in the top layer, so the table's scroll box cannot clip them.
- **Blazor rows cross to JavaScript as UTF-8 JSON bytes**, and only when the `Rows` reference changes.
- **Thin versions of all three demos come first.** SPEC.md asks for at least one. Blazor hosting is the least certain part, so it is proved early.
- **TypeScript 6.0, not 7.** typescript-eslint does not support 7 yet. `@playwright/test` 1.66.1 matches the browsers on this machine.

## How every task is done

1. Write the test, see it fail, write the code, see it pass.
2. Run `npm run typecheck`, `npm run lint`, `npm test`, the browser tests touched by the task, and `npm run build`.
3. Commit only the task's files and its tick in `tasks/todo.md`.

Browser tests for features run against `/demo/html`, or set their own columns and rows on a test page. All three demos run at each checkpoint.

## Tasks

File lists name the main files. Sizes: S is 1–2 files, M is 3–5, not counting tests and configuration.

### Phase 1: The whole chain, thin

#### Task 1: Toolchain and a minimal `<data-table>` (M)
- Accept: `columns` and `rows` show as a real table in an open shadow root with `header`, `row` and `cell` test ids; `<b>` shows as written.
- Accept: properties set before definition take effect; loading the module twice does not throw.
- Accept: the build writes `dist/data-table.js` and `.d.ts`; type check, lint and Vitest run.
- Verify: Playwright test of the basic use in TASK.md.
- Depends on: none
- Files: `package.json`, `scripts/build.mjs`, `packages/table/src/data-table.ts`, `playwright.config.ts`

#### Task 2: Demo server and plain HTML demo (M)
- Accept: `npm ci && npm run build && npm start` serves `/data-table.js`, `/demo/html` with the orders, and `orders.json` on port 5090.
- Accept: `git status` is clean after the build.
- Verify: Playwright against the built site: first row is `ORD-00001`.
- Depends on: 1
- Files: `dotnet/DemoServer/Program.cs`, `site/demo-html/`, `scripts/build.mjs`, `.gitignore`

#### Task 3: Thin React package and demo (M)
- Accept: `<DataTable columns rows />` shows the same rows at `/demo/react`; the build writes a `.tgz`.
- Verify: Playwright: `/demo/react` first row is `ORD-00001`.
- Depends on: 2
- Files: `packages/react/src/index.ts`, `site/demo-react/`, `scripts/build.mjs`

#### Task 4: Thin Blazor package and demo (M)
- Accept: `<DataTable TRow="Order" />` shows the same rows at `/demo/blazor` from the published output; the package loads its own script.
- Accept: the build writes a `.nupkg` and needs no workload.
- Verify: Playwright: `/demo/blazor` first row is `ORD-00001`.
- Depends on: 2
- Files: `dotnet/DataTable.Blazor/DataTable.razor`, `dotnet/DataTable.Blazor/wwwroot/`, `dotnet/DemoBlazor/`, `dotnet/DemoServer/Program.cs`

**Checkpoint 1:** a clean clone builds and starts; all three demos show the orders.

### Phase 2: The table, with rows in the browser

#### Task 5: Query state (S)
- Accept: `query` reads the whole query and merges a part; a new search, filter, sort or page size without a page gives page 1.
- Accept: unknown columns and wrong types are ignored; the query can be set before columns and rows.
- Accept: `data-table-query-change` fires for table changes only.
- Verify: unit tests for the merge rules.
- Depends on: 1
- Files: `model/query.ts`, `data-table.ts`

#### Task 6: Column types and the look of the reference (M)
- Accept: numbers, dates and statuses show as in the reference, empty values as `–`, statuses with dot and text.
- Accept: fixed row height, ellipsis with tooltip; `locale` changes formats.
- Verify: unit tests for formatting; screenshot beside `reference/table.png`.
- Depends on: 1
- Files: `model/format.ts`, `view/body.ts`, `view/styles.ts`

#### Task 7: Sorting (M)
- Accept: a click steps ascending, descending, original; English collation; empty values last both ways; status by choice order; ties keep their order.
- Accept: Shift and click, Enter or Space builds a sort of several columns, with numbers in the headings and `aria-sort`.
- Verify: unit tests for the comparator; Playwright for mouse and keyboard.
- Depends on: 5, 6
- Files: `model/sort.ts`, `view/header.ts`

#### Task 8: Paging (M)
- Accept: `page-info` and `data-total` are right; 10, 25, 50, 100 and all work; a page past the end moves to the last.
- Accept: dead buttons are disabled and focus moves to a usable neighbour.
- Verify: unit tests; Playwright.
- Depends on: 5
- Files: `model/page.ts`, `view/pager.ts`

#### Task 9: Large pages (M, high risk)
- Accept: over 100 rows, only rows near the view are in the DOM; the focused row stays; widths and scroll position are stable; headings stick.
- Accept: `aria-rowcount` and `aria-rowindex` are set.
- Accept: changing to all rows takes at most 500 ms and a scroll jump at most 200 ms.
- Verify: unit tests for row positions; first Playwright performance tests at 2× throttling.
- Depends on: 7, 8
- Files: `model/virtual.ts`, `view/body.ts`

#### Task 10: Search (M)
- Accept: matches text columns of a row and of its nested rows, ignoring case and outer spaces; `SHP-00002-1` finds only `ORD-00002`.
- Accept: typing applies within 100 ms; nothing found shows `table-empty`; the live region announces the count.
- Verify: unit tests; Playwright; performance with 10,000 on one page.
- Depends on: 5, 8
- Files: `model/search.ts`, `view/toolbar.ts`, `view/states.ts`

#### Task 11: Filter rules (S)
- Accept: text, choices and ranges as in SPEC.md, combined with each other and the search.
- Accept: `berg`, Shipped and Delivered, 5000–20000, total descending gives 246 rows with `ORD-06499` first.
- Verify: unit tests, including that case over all orders.
- Depends on: 7, 10
- Files: `model/filter.ts`, `model/local-source.ts`

#### Task 12: Filter panels (M)
- Accept: text, choice, date and number panels with the test ids of TASK.md, applying at once.
- Accept: one open at a time; Escape and outside click close; Escape returns focus; never clipped, also with no rows.
- Verify: Playwright.
- Depends on: 11
- Files: `view/filter-panel.ts`, `view/header.ts`

#### Task 13: Active filter chips (S)
- Accept: chips read as in the reference and remove their filter; `filter-clear` removes search and filters, keeping sort and page size.
- Accept: a query set by the application shows in search field, panels, chips, headings and paging.
- Verify: unit tests for chip text; Playwright.
- Depends on: 12
- Files: `view/toolbar.ts`

#### Task 14: Nested tables (M, high risk)
- Accept: two levels, `open-button` only where there is something below, `data-level` and `data-row-id` right, each with a name.
- Accept: nested tables sort on their own; open rows stay open through sorting, filtering and paging.
- Accept: works with all rows on one page.
- Verify: Playwright; screenshot beside `reference/nested.png`.
- Depends on: 7, 9
- Files: `view/nested.ts`, `view/body.ts`, `model/virtual.ts`

#### Task 15: Theme (M)
- Accept: `auto` follows the system also while open; `light` and `dark` override.
- Accept: `--data-table-…` properties and `::part()` names work; both themes pass axe contrast.
- Verify: Playwright with emulated colour scheme; screenshots.
- Depends on: 6, 12, 14
- Files: `view/styles.ts`, `data-table.ts`

**Checkpoint 2:** features 1–7 work in all three demos; the performance limits hold with rows in the browser.

### Phase 3: Rows from the server

#### Task 16: Server source in the component (M)
- Accept: `dataSource` gets the query and an abort signal; only the latest reply shows; old rows go at once.
- Accept: failure, bad reply or 15 s gives `table-error`; `table-retry` repeats; `loading`, `error`, `reload()` and `data-table-retry` work.
- Accept: the old total is hidden after search or filter changes and kept for page and sort.
- Verify: Playwright with a controllable fake source, including late replies.
- Depends on: 13
- Files: `model/remote-source.ts`, `data-table.ts`, `view/states.ts`

#### Task 17: C# query engine and endpoint (M)
- Accept: `POST /api/orders/query` follows the rules of tasks 7, 10 and 11 and returns `{ rows, total }`.
- Accept: unknown fields or invalid values give 400.
- Verify: xUnit, including the 246-row case.
- Depends on: 2, 11
- Files: `dotnet/DemoServer/OrderQuery.cs`, `Program.cs`, `dotnet/DemoServer.Tests/`

#### Task 18: Server source in the HTML and React demos (S)
- Accept: `?source=server` asks for one page at a time, after about 250 ms of no typing.
- Accept: the demos show loading and error states while fetching.
- Verify: Playwright with blocked and delayed requests.
- Depends on: 3, 16, 17
- Files: `site/demo-html/`, `site/demo-react/`

#### Task 19: Parity (S)
- Accept: a list of queries gives the same ids in the same order from both sources over all 10,000 orders, with several sort columns and nested search matches.
- Verify: the parity test.
- Depends on: 17, 18
- Files: `e2e/parity.spec.ts`

**Checkpoint 3:** parity passes; server demos behave as browser demos.

### Phase 4: Complete the adapters

#### Task 20: React package, whole API (M)
- Accept: props mirror the element, plus `onQueryChange`, `onRetry`, `className`, `style`, `ref`; types included; import without a DOM does not throw.
- Accept: re-rendering does not reload, change page or close rows.
- Verify: Vitest with a test DOM; Playwright on `/demo/react`.
- Depends on: 16
- Files: `packages/react/src/index.ts`, `site/demo-react/`

#### Task 21: Blazor data: rows, query and provider (M, high risk)
- Accept: rows are sent only when the `Rows` reference changes; `@bind-Query` works.
- Accept: `DataProvider` gets a `CancellationToken` that is cancelled for stale requests; `/demo/blazor?source=server` works.
- Verify: Playwright on both Blazor sources, counting row transfers; parity on Blazor.
- Depends on: 16, 17
- Files: `DataTable.razor`, `DataTable.Blazor/wwwroot/data-table.blazor.js`, `DemoBlazor/`

#### Task 22: Blazor package, remaining parameters (S)
- Accept: `Nested`, `RowKey`, `PageSize`, `Theme`, `Locale`, `Label`, `Loading`, `Error`, `OnRetry`, extra attributes and `ReloadAsync()` work.
- Verify: Playwright on `/demo/blazor`; fresh-project check in task 23.
- Depends on: 21
- Files: `DataTable.razor`, `data-table.blazor.js`

#### Task 23: Packages in fresh projects (M)
- Accept: `npm run test:packages` installs the `.tgz` in a new React 19 TypeScript project and the `.nupkg` in a new Blazor WebAssembly project, builds and publishes them, and sees rows in a browser.
- Verify: the script itself, with its own NuGet cache so no old package is reused.
- Depends on: 20, 22
- Files: `scripts/test-packages.mjs`

**Checkpoint 4:** both packages work outside the repository.

### Phase 5: Documentation and final checks

#### Task 24: Documentation page (M)
- Accept: `/` has the sidebar and sections of `reference/documentation.png`, a live example and demo links, in light and dark.
- Accept: every public member of element, React and Blazor is listed, with saving and restoring the query.
- Verify: Playwright checking links, live example and that each member appears; screenshot beside the reference.
- Depends on: 20, 22
- Files: `site/docs/`, `scripts/build.mjs`

#### Task 25: Accessibility and keyboard (M)
- Accept: no axe violations for the table, open filter, open nested tables and each state, in both themes.
- Accept: every action in features 1–10 works with the keyboard alone.
- Verify: `e2e/accessibility.spec.ts`, `e2e/keyboard.spec.ts`; read the accessibility tree.
- Depends on: 18, 21, 24
- Files: the two tests, fixes in `view/`

#### Task 26: Performance suite (S)
- Accept: `npm run test:perf` passes the four limits on all three demos, also with several sort columns and a search that reads nested rows.
- Verify: the suite, with measured times reported.
- Depends on: 14, 21
- Files: `e2e/performance.spec.ts`

#### Task 27: Final check (M)
- Accept: behaviour tests pass on three demos × two sources; a clean clone builds, starts and passes all tests.
- Accept: every success criterion in SPEC.md is ticked with its evidence; `Status:` set to `implemented`.
- Verify: screenshots beside all reference images; a short run in Firefox and WebKit.
- Depends on: all
- Files: `e2e/`, `SPEC.md`

**Checkpoint 5:** done; report results, any deviation from TASK.md and anything left.

## Risks and mitigations

| Risk | Impact | Mitigation |
| --- | --- | --- |
| Blazor hosting and static assets in .NET 10 behave differently from older versions | High | Task 4 proves it from published output; check Microsoft's documentation |
| Sending 10,000 nested orders from Blazor is slow | Medium | UTF-8 bytes, only on a new reference; measured in tasks 21 and 26 |
| Open nested tables upset scrolling when only some rows are drawn | High | Row heights include open tables; tasks 9 and 14 test it |
| Browser and .NET sort or lower-case some text differently | High | Same rules in both; parity over all orders in task 19 |
| Performance tests vary from machine to machine | Medium | Measure inside the page, run alone, report the margin |
| Safari and Firefox differ from Chromium | Low | Short run in both in task 27 |

## Open questions

None that block the build. Assumptions 7–11 in SPEC.md are marked as not yet reviewed; approving this plan accepts them.

Choices made here that can be changed at approval:

- The weight column is headed `Weight (kg)`, as in `reference/nested.png`.
- Commits go on a new branch, `data-table-v1`, not on `main`.
