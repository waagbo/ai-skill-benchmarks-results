# 02: Paging

Part of the [Data table spec](../spec.md).

**What to build:** A user moves through all 10,000 orders page by page and chooses how many rows to see, in all three demos with a **Browser source**.

**Blocked by:** 01

**Status:** resolved

- [x] The query logic is a pure module (rows, columns and query in, one page and the total out) with unit tests for paging.
- [x] `page-first`, `page-previous`, `page-next` and `page-last` work, and those that lead nowhere are disabled.
- [x] `page-size` is a native select with 10, 25, 50 and 100 (`all` is ticket 04). It starts at 25, and changing it shows the first page.
- [x] `page-info` reads like "1–25 of 10,000" or "0–0 of 0" and has `data-total`.
- [x] The controls work from the keyboard, have accessible names and keep focus in a sensible place. The new range is announced.
- [x] New rows from the application keep the current page, or go to the last one that exists.
- [x] Columns written inline in React, and re-rendering in Blazor, do not move the user off their page.

## Comments

- The footer is `packages/element/src/pager.ts`. When the focused button becomes disabled, focus moves to the button leading the other way, or to the page size.
- The range is announced by `page-info` being a polite live region. Not tried with a screen reader.
- Inline columns in React, and re-rendering in Blazor with new columns and rows, were checked with temporary demo changes that are not committed. The committed test covers new columns on the element.
- Column widths can still differ between pages; ticket 04 covers widths.
