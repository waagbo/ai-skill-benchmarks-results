The `<data-table>` component is built, with the React package, the Blazor NuGet package, the demo site and the documentation page. `npm ci && npm run build && npm start` serves it on http://localhost:5090, and the two packages land in `artifacts/`.

**Verified**
- 94 browser tests and 6 unit tests pass. They cover all three demos with both data sources, including 300 random queries that give identical rows from the browser and the server.
- The search and filters in `reference/table.png` give the same "1–25 of 246" and the same rows.
- With 10,000 rows and the processor slowed 2×:

| Action | Measured at most | Limit |
| --- | --- | --- |
| Sort, search, filter | 90 ms | 300 ms |
| Switch to all rows on one page | 26 ms | 500 ms |
| Jump while scrolling | 25 ms | 200 ms |

- A clean copy of the sources builds and starts, and git sees only source files afterwards.
- The `.tgz` and `.nupkg` also work when installed in fresh React and Blazor apps.

**Not verified:** I only tested in Chromium, not Firefox or Safari. Accessibility was checked with axe and keyboard tests, not with a real screen reader, so please try one before relying on that requirement.

**Behaviour you might not expect**
- **Sorting:** empty values come last, as you chose. Status sorts in process order and text in English alphabetical order, as I recommended.
- **Long pages:** above 150 rows on a page, only the rows near the view exist in the page, which keeps it fast. The browser's "find in page", and any check that counts rows, will only see those.
- **Server row count:** it stays visible while loading or after an error, as in `states.png`. After a new search or filter it is blank until the server answers.
- **Blazor speed:** with all orders in the browser, the first rows take about 2.3 s. Fetching all rows from the server takes about 1 s.
- **Language:** interface texts, dates and numbers are English only.
- **Status filters:** with a server data source, give a status column its `options`. Otherwise the filter only lists values seen so far.

**Technology:** I didn't deviate from the table in TASK.md.

Nothing is committed yet; tell me if you want me to commit it.

---

I committed the work locally in six steps on `main`, the branch you started on. Nothing is pushed, and the working tree is clean.

| Commit | Content |
| --- | --- |
| `a2886cc` | The `<data-table>` web component, its unit tests and the workspace setup |
| `b1a010e` | The React package |
| `a6bb5ef` | The Blazor package |
| `c202e35` | The demo site and the build and start scripts |
| `d2c341a` | The documentation page |
| `4adb20f` | Browser tests and the README |

A fresh clone of `main` builds with `npm ci` and `npm run build`, passes all 6 unit tests and 94 browser tests, and stays clean afterwards.

`npm run build` works from `c202e35` onwards. The three commits before it can't be built that way, because the build script only arrives with the demo site.
