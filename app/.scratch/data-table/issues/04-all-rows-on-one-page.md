# 04: All rows on one page

Part of the [Data table spec](../spec.md).

**What to build:** A user chooses "all" and works with 10,000 rows on one page without waiting or seeing blank space, in all three demos.

**Blocked by:** 02

**Status:** resolved

- [x] `page-size` offers `all`, and `page-info` then reads "1–10,000 of 10,000".
- [x] Changing to all 10,000 rows takes at most 500 ms.
- [x] Rows are visible within 200 ms after jumping to any position.
- [x] Screen readers are told the total and each row's number, even when only part of the page is drawn.
- [x] The row holding focus stays drawn, column widths don't shift while scrolling, and the arrow and page keys scroll the rows.
- [x] A script, run on demand, measures these limits against the running demo.
- [x] The method chosen for drawing is recorded as a decision record if it limits what the browser can do, such as Ctrl+F or printing.

## Comments

- Worst times from `npm run measure` (headless Chromium, development machine, browser source): change to all 16 ms of 500, rows after a jump 38 ms of 200.
- The method is in ADR 0003. Pages of up to 100 rows are drawn in full.
- Rows have nothing focusable yet, so the test of the focused row makes a row focusable itself. Rows of different heights were checked with a throwaway harness, to be covered by ticket 06's **Open rows**.
- Screen reader support is verified through the ARIA attributes, not with a screen reader.
- With a **Server source**, `all` reaches both C# `Query` records as a null `PageSize`.
- Column widths only grow until the columns or **Format language** change. A **Server source** knows only the pages it has fetched, so paging can still widen a column there.
