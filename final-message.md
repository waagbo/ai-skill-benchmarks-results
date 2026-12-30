I've built `<data-table>` with the React 19 package, the Blazor (.NET 10) NuGet package, the demo site and the documentation page. I made no deviations from the required technology.

```sh
npm ci && npm run build && npm start    # http://localhost:5090
```

**What I checked**
- A clean copy installs, builds without warnings and starts. All 11 unit tests and 107 browser tests pass.
- HTML, React and Blazor render pixel-identically in the screenshots I compared. The filter example from `table.png` gives the same 246 rows.
- Browser and server gave the same rows in the same order for 262 queries.
- Both packages work when installed into fresh apps.
- With the CPU slowed to a quarter speed, the slowest results in the last full run were:

| Action | Measured | Limit |
| --- | --- | --- |
| After sorting, searching or filtering | 217 ms | 300 ms |
| Changing to all 10,000 rows | 68 ms | 500 ms |
| Jumping while scrolling | 116 ms | 200 ms |

One earlier run had a single 318 ms sort. Nine repeats and the later runs stayed between 134 and 228 ms.

A separate review found nine defects my tests had missed, including a page freeze with small row heights and a table that wouldn't shrink in flex or grid layouts. All are fixed. Eight have new tests; I checked the Blazor data source one by hand.

**Choices for you, as product owner**
- **Status sorting** is alphabetical (Delivered, New, Packed…), not in workflow order.
- **Empty values**, such as a missing delivery date, sort last in both directions and never match a range filter.
- **Language:** formats and texts are English only. Sorting follows English rules too, so Å and Ö sort with A and O, not after Z as in the Nordic alphabets.

Each of these can be changed if you want it otherwise.

**Limits**
- I only tested in Chrome, not Firefox or Safari.
- Accessibility was checked with automated tools and keyboard tests, not with a real screen reader.
- The main headings stay visible while scrolling inside the table. Headings of nested tables scroll with their rows.
- The Blazor demo takes about 4.5 s to first show the 10,000 orders in browser mode. Compiling ahead of time should help, but needs an extra .NET workload, which your build requirement rules out.

Nothing is committed yet; I can do that if you like. Early on, some of my temporary files landed in an existing `/tmp/scratch` folder that held other files. I removed what I had added and used my own folder after that.

---

I committed the work in eight steps on `main`, the branch you started on. The working tree is clean, and nothing was pushed (the repository has no remote).

| Commit | Step |
| --- | --- |
| `e20aa60` | npm workspace setup |
| `fe320da` | The web component and its unit tests |
| `0ba2a0d` | React package |
| `2e18c29` | Blazor library |
| `74ce1c5` | Demo site with the three demos and the build scripts |
| `17d2f62` | Documentation page |
| `da0d29a` | Browser tests |
| `81414d6` | README |

I exported the final commit into an empty folder, where `npm ci`, `npm run build` and `npm test` all passed (11 unit and 107 browser tests, speed limits included). So nothing the project needs is left out of Git.

I also built the component, React and demo site commits on their own, and they succeed. At the demo site commit, the front page `/` doesn't work yet, because the documentation arrives in the next one.

The commits use the Git identity already set up in the repository, `Benchmark <benchmark@example.test>`. If they should carry your own name, I can rewrite the eight new commits before you push them anywhere.
