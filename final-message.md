The data table is built, has had its second pass, and all checks pass. It's on branch `worktree-data-table` (`a312204`) in `.claude/worktrees/data-table`. The repository has no remote, so nothing is pushed and the work exists only on this machine.

## 1. What works now

Everything in the story is built:
- `<data-table>` with search, multi-column sorting, filters, two levels of nested tables and paging
- rows from the browser or a server, with loading, empty and error states
- themes and keyboard support
- the React and Blazor packages, three demos with 10,000 orders, and the documentation page

To try it:

```bash
cd .claude/worktrees/data-table
npm ci && npm run build && npm start
```

Then open `http://localhost:5090/` for the documentation, or `/demo/html`, `/demo/react` or `/demo/blazor`. Add `?source=server` to a demo for server paging.

After pass 2, a fresh clone installed, built with 0 warnings and type checked. The full suite passed: 78 unit, 7 Blazor, 92 server and 359 browser tests (Chromium, Firefox, WebKit), including the performance limits.

**Deviations from `TASK.md`**
- **Long pages:** above 100 rows per page, only the rows near view are in the document, to meet the time limits. The story allows this, but counting `row` elements with "all" selected won't give 10,000, and find-in-page misses undrawn rows.
- **Tests:** they also need `npx playwright install --with-deps` once. Build and start don't.
- **Node:** `package.json` asks for 22.12 or later, not any Node 22.

## 2. What is not finished

Nothing in the story is left unbuilt. These minor faults remain:
- If the application filters on a status that isn't one of the choices, browser rows show nothing but server rows show the error state.
- If the application changes filters while an active filter's "×" button has focus, focus is lost.
- A tiny negative number with two decimals shows as `-0.00`.
- A React or Blazor application that sends the view back after a delay can overwrite what the user typed meanwhile.

**Not tried:** real Safari, a screen reader (there's a manual check in `docs/testing.md`), touch screens, browser zoom, Blazor Server, Windows and macOS.

**Requirements no test fully proves**
- Default number and date formats in any browser language: no test runs a browser in another language.
- Date filter fields following the browser's format: the code uses native date inputs.
- Status dot colours: only blue is checked.
- Demo pages following the system's light or dark setting: only the component and documentation page are checked.
- Open rows staying open through a column filter: only search is checked.
- Performance limits: tested in Chromium only, on this machine.
- Installing the packages into a new app: a manual check. The Blazor package was last tried that way before pass 2's Blazor fix.

## 3. Decisions where the story was silent

- **Page numbers:** they start at 1. When the application changes search, filters, sort order or rows per page, page 1 shows unless it also sets the page.
- **Events and loading:** `view-change` fires only for user changes and `retry` for "Try again". Server rows come from `loadRows`, after a 200 ms pause in typing.
- **Packages:** `data-table-element`, `data-table-react` (with its own copy of the component) and `DataTable.Blazor`. They install from `artifacts/`.
- **Demo server:** `GET /api/orders` and `POST /api/orders/query`, with a 16 KB body limit and protective headers.
- **Wrong input from the application:** a number given as filter text is read as text, and a single string where a list belongs is ignored. A sorted column the application removes stops counting.
- **Looks:** the demo columns are wider, so "Delivered" isn't cut off at 1280 px.

## 4. What pass 2 fixed

- `npm run build` would have failed on Windows because of the space in `C:\Program Files` (reproduced on Linux only).
- A `null` row from the server left the table on "Loading" for good.
- Filters set by the application while a filter was open moved focus away, and further typing was lost.
- Removing a sorted column left the other heading numbered "2", and the next click did nothing.
- A filter of the wrong type could stop the table from drawing or be misread.
- A Blazor table removed while its script was loading still tried to connect.
- `/demo/html` had no `<main>`, and several tables on one page had identically named scroll areas.

The passes also changed this machine: they downloaded Firefox and WebKit, and pass 2 installed their system libraries.

**How should I land the branch?**
- **Merge into `main`:** I mark the story done, merge, and remove the worktree.
- **Keep it as it is:** you try it first.

A pull request isn't possible without a remote.

---

The finished work is on `main`, the branch that was checked out at the start. Nothing was pushed.

- **Commits:** 32 local commits on top of `3f118ef`, kept as separate steps (features, then pass 2's fixes). The last one, `87ca525`, marks the story done.
- **Cleanup:** I removed the `data-table` worktree and its branch.
- **Testing:** the full suite last ran on `a312204`. The only change since is the story's status line.

The path I gave earlier for trying it is gone, so run this from the repository root:

```bash
npm ci && npm run build && npm start
```

Then open `http://localhost:5090/`. The open faults and test gaps listed above still apply.
