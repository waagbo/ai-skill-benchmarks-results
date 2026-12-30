# 03: Server source

Part of the [Data table spec](../spec.md).

**What to build:** With `?source=server`, each demo gets one page at a time from the demo's JSON API, through a function the application gives the table (ADR 0001). The user sees when rows are loading or could not be loaded, and can try again.

**Blocked by:** 02

**Status:** resolved

- [x] `loadRows` receives the query and an abort signal and resolves to the rows and the total. When it is set, `rows` is ignored.
- [x] React has the same as a prop, and Blazor as a C# delegate with a cancellation token.
- [x] A load function that is new on every React render causes no new request. `reload()` works in all three.
- [x] The demo API, under `/api/`, takes a query and returns the page and total. The server does the paging.
- [x] `table-loading` shows while waiting, no old rows stay on screen, and only the reply to the latest request is used.
- [x] A failed request shows `table-error` with `table-retry`, which repeats the same query.
- [x] `page-info` shows position and total, and `data-total` is set, only when the total is known for the current query.
- [x] With a **Browser source**, the application can set `error` when its own fetch failed, and "Try again" raises `retry`. The demos use this.
- [x] State changes are announced.
- [x] A test sends the same queries to the query logic and the demo server and gets the same rows in the same order. Later tickets add their cases to it.
- [x] Between them, the browser tests use both sources and cover the error state and trying again.

## Comments

- `POST /api/orders/query` takes `{ page, pageSize }` and returns `{ rows, total }`.
- Replacing `loadRows` with another function fetches nothing; the next request, or `reload()`, uses it.
- With a **Server source** the total is remembered across page changes, so paging stays usable while loading. `reload()` forgets it.
- After "Try again" with the keyboard, focus moves to the page size.
- Both C# `Query` records take a whole number for `pageSize`; `all` (ticket 04) needs handling in them.
