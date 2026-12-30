# 08: Text and status filters

Part of the [Data table spec](../spec.md).

**What to build:** A user narrows the orders by one column's text or by statuses, sees the **Active filters** above the table and removes them there, in all three demos and both sources.

**Blocked by:** 07

**Status:** resolved

- [x] Text and status columns have a `filter-button`. `filter-panel` exists only while open, and one is open at a time.
- [x] Escape or a click elsewhere closes the panel, keeps what was entered and returns focus to the button.
- [x] `filter-text` keeps rows whose value contains the text, by the same rule as **Search**.
- [x] Each **Choice** is a `filter-option` with `data-value`. A click selects or clears it, and nothing chosen means no filter.
- [x] Filters work at once, without an apply button, and a filtered column's button stands out.
- [x] **Active filters** read like `Customer: “berg”` and `Status: Shipped, Delivered`, and each can be removed.
- [x] `filter-clear` ("Clear all") appears with a search or an **Active filter** and removes both, keeping the **Sort order**.
- [x] **Search** and all filters apply together, and a change shows the first page.
- [x] The query carries the filters, the demo server applies the same rules, and typing behaves as in **Search** with a **Server source**.
- [x] Unit tests cover these filters, and the comparison test with the server includes them.
- [x] With 10,000 rows in the browser, new rows are visible within 300 ms, delay included, with 25 rows and with all.

## Comments

- A click elsewhere returns focus to the filter button only when the click lands on nothing that takes focus (cells, blank space, text). A click on another control, such as the search field, closes the panel and leaves focus on that control, so that it can be used at once. Tabbing out of the panel closes it too.
- Filters cross in the query as `filters: [{ field, text }]` or `[{ field, values }]`, in the order of the columns; `values` in the order of the Choices.
- A filter is dropped when the application removes its column, or changes its type so that the condition no longer fits.
- Speed, measured with `npm run measure` on the development machine: at most 20 ms for a filter change, with 25 rows and with all, in all three demos. Filters apply without delay in a Browser source.
