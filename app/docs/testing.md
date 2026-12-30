# Testing

Run `npm test` before a merge. It builds everything, and then every test must pass. `npm run typecheck` must also pass.

The browser tests need the browsers: run `npx playwright install --with-deps` one time on a machine.

![Testing](testing/testing.drawio.svg)

## Test types

| Type | Command | Runs | Catches | Fakes |
| ---- | ------- | ---- | ------- | ----- |
| Unit | `npm run test:unit` | by hand, in `npm test` | wrong rules for text, formats, search, sorting, paging, loading and the row window, a path that Windows cannot run | the server in loader tests, the clock, the Windows platform in the build script test |
| .NET | `npm run test:dotnet` | by hand, in `npm test` | wrong query results, accepted bad input, wrong parameters to the element | the browser side of Blazor (bUnit) |
| Browser | `npm run test:e2e` | by hand, in `npm test` | wrong behaviour in real browsers, broken demos and documentation | the server in component tests, the .NET component in the script test |
| Performance | `npx playwright test --project=performance --no-deps` | with the browser tests, after them | a limit of `TASK.md` that is exceeded | nothing |
| Types | `npm run typecheck` | by hand | type errors in TypeScript and C# | nothing |

`npm run test:unit`, `test:dotnet` and `test:e2e` use the last build, so run `npm run build` first.
`NO_SERVER=1 npx playwright test component` runs the component tests without the demo site.

## Coverage

| Part | Unit | .NET | Browser | By hand | Not covered |
| ---- | ---- | ---- | ------- | ------- | ----------- |
| Table component | text rule, formats, search, filters, filters of the wrong kind, sorting, pages, loader, row window | | rows, sorting, filters, paging, nested tables, server rows, states, view, view changes from the application while a filter is open, keyboard, themes, bad rows from the application and from a server, performance | screen reader, look | real Safari, touch screens, browser zoom |
| React package | renders on a server | | props, view changes, retry | installation | |
| Blazor package | | parameters, events, loading, cancel, removal while the script loads | script between .NET and the element, the demo | installation, view parameters in a real application | Blazor Server |
| Demo server | | shared cases, known totals, bad input, broken requests, headers | same rows as the browser for 200 views | | many users at the same time |
| Demo pages | | | three demos with both data sources, their main landmark, documentation, its examples and its API lists | look | a clean machine |
| Build scripts | a path with a space in it | | | | a build on Windows or macOS |

The shared cases in `tests/shared/query-cases.json` run against `query.ts` and `OrderStore.cs`.

## Manual checks

### Screen reader

When: a change to headings, filters, nested tables, states or announcements.

1. Open `/demo/html` with NVDA on Windows or VoiceOver on a Mac.
2. Move through the headings. The reader must say each column name and the sort order.
3. Sort by two columns. The reader must say the place of each sorted column.
4. Open a row. The reader must say that the row is open.
5. Type a search. The reader must say how many rows match.

### Look

When: a change to the styles.

1. Open `/demo/html` in a window 1280 pixels wide.
2. Set up the view of `reference/table.png`, and open the rows of `reference/nested.png`.
3. Compare with the images, in light and in dark. No heading must be cut off.

### Packages

When: a change to what a package exports, or before a release.

1. Run `npm run build`.
2. Make a new React application with TypeScript, and install both `.tgz` files from `artifacts/`.
3. Import `data-table-react` and `data-table-element`. The type check and the build must pass, and the table must show.
4. Make a new Blazor WebAssembly application, and add `DataTable.Blazor` with `artifacts/` as a source.
5. Give the component rows, a `Search` parameter and `OnViewChange`. Publish it. The table must show and the callback must run.
