# 07: Search

Part of the [Data table spec](../spec.md).

**What to build:** A user types in one field and sees the orders that contain the text, in themselves or in their shipments and items, in all three demos and both sources.

**Blocked by:** 06

**Status:** resolved

- [x] The `search` field works as the user types.
- [x] Spaces at the ends are removed. The text must appear within a single value of a text column of the row or of any row nested under it. Only case is ignored, and status values are not searched.
- [x] Rows do not open by themselves, an opened **Nested table** shows all its rows, and open rows stay open.
- [x] A new search shows the first page. With no matches, `table-empty` shows "Nothing found" and `page-info` reads "0–0 of 0".
- [x] The query carries the text, and the demo server applies the same rules.
- [x] With a **Server source**, typing shows loading at once, the request waits for a short pause, and only the latest reply is used.
- [x] The number of matches is announced.
- [x] Unit tests cover search, including nested rows, and the comparison test with the server includes these cases.
- [x] With 10,000 rows in the browser, new rows are visible within 300 ms of typing, delay included, with 25 rows and with all. The speed script measures it.

## Comments

- The pause before a Server source is asked is 250 ms. A Browser source searches at once; with 10,000 rows the worst search measured was 21 ms (`npm run measure`, headless Chromium on the development machine).
- "Announced" is the page information, which already was a live region. A search that leaves the number and page as they were says nothing new.
- `Query` has a new `search` field, always present (`Search` in C#).
- The search field made the table taller, so the all-rows test now scrolls the rows into view before looking at points in them.
