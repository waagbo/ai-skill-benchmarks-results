# Testing

Before a merge, run `npm run build` and then `npm test`. All tests must pass. The repository has no CI service, so a person runs them.

Do these steps one time on a new machine:

```sh
npm ci
npx playwright install --with-deps chromium firefox webkit
```

![Testing](testing/testing.drawio.svg)

## Test types

| Type | Command | Runs | Catches | Fakes |
| ---- | ------- | ---- | ------- | ----- |
| Type check | `npm run test:types` | by hand, in `npm test` | type errors in the tests (the build checks the other code) | nothing |
| Unit | `npm run test:unit` | by hand, in `npm test` | wrong sort, search, filter, page or format rules | nothing |
| Browser | `npm run test:e2e` | by hand, in `npm test` | wrong behaviour of the demos, keyboard and accessibility (axe) errors | server failures and delays |
| Parity | `npx playwright test parity --project=chromium --no-deps` | part of the browser tests | a server that gives different rows than the browser | nothing |
| Timing | `npx playwright test --project=performance --no-deps` | part of the browser tests, after the others | actions with 10,000 rows that are too slow | a slow processor (half speed) |
| Package | `npm run test:packages` | by hand, in `npm test` | a package that a new app cannot install or use | the source of the rows |

- The browser tests start the demo site with `npm start`. If a server already runs on port 5090, they use that server. Stop it after a new build.
- The package tests install from the npm and NuGet registries, so they need a network.
- To see which lines the unit tests run, use `node --test --experimental-test-coverage "packages/*/test/*.test.ts"`.

## Coverage

| Part | Unit | Browser | Parity and timing | Package | By hand | Not covered |
| ---- | ---- | ------- | ----------------- | ------- | ------- | ----------- |
| Web component | sort, search, filters, pages, formats, chip texts | each feature, states, late answers, no answer, keyboard, focus, nested tables, long pages and their row numbers, axe, basic use | the time limits, in Chromium | | look, screen reader | touch screens, real Safari and Edge, time limits in Firefox and WebKit, more than 10,000 rows, equal row ids |
| React package | | the React demo | | types, server render, each prop, strict mode | | hydration in a server framework |
| Blazor library | | the Blazor demo, a source that runs out of time | | publish, each parameter, reload, cancel, removal | | Blazor Server, Blazor Web App render modes, AOT |
| Demo server | | pages, rows from the server | same rows as the browser, bad queries | | | load, very large requests |
| Documentation page | | live examples, links, names of the API, axe | | | look | the code samples are not compiled, React and Blazor names are not compared with the code |

## Manual checks

### Look

When: a change to the styles or the markup of the table or the documentation page.

1. Run `npm run build` and `npm start`.
2. Open `http://localhost:5090/demo/html` in a window 1280 wide.
3. Make the choices that the images in `reference/` show: search, filters, sort order, open rows.
4. Each part must look as the image shows it: spaces, colours, icons and text.
5. Open `http://localhost:5090/` and compare it with `reference/documentation.png`.

### Screen reader

When: a change to the headings, the filters, the rows or the status messages.

1. Open `http://localhost:5090/demo/html` with NVDA on Windows or VoiceOver on a Mac.
2. Go to the headings. The reader must say the name of the column and the sort order.
3. Search for `xyz`. The reader must say "Nothing found".
4. Clear the search and open a filter. The reader must say the name of the filter. `Escape` must go back to its button.
5. Open a row. The reader must say that the button is open, and it must reach the nested table.
6. Close the row. Choose "All" rows per page, and go down some rows. The reader must say each row number, of 10,001 rows.
