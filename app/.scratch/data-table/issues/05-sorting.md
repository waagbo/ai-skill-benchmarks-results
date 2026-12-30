# 05: Sorting

Part of the [Data table spec](../spec.md).

**What to build:** A user sorts by one or several columns and sees which comes first, in all three demos and both sources.

**Blocked by:** 03

**Status:** resolved

- [x] The `sort-button` is the heading's name with its arrows. A click without Shift on the only sorted column moves it on: ascending, descending, **Original order**. On any other column it sorts by that column alone, ascending.
- [x] Shift-click changes only that column: added last ascending, then descending in the same place, then removed. Shift+Enter and Shift+Space do the same, and no text gets selected.
- [x] Rows equal in every sorted column keep the **Original order** in both directions, and **Empty values** come last in both directions.
- [x] Text sorts in **Text order** (ADR 0002), status in the order of its **Choices** (other values after them), numbers and dates by value.
- [x] A sorted heading shows its direction and, with several sorted columns, its place. Column widths don't shift.
- [x] Every sorted heading has `aria-sort`, and the button's accessible name gives direction and place.
- [x] Changing the **Sort order** shows the first page, keeps focus on the button and is announced.
- [x] The query carries the **Sort order** as a list, and the demo server applies the same rules.
- [x] Unit tests cover sorting, including by several columns, and the comparison test with the server includes these cases.
- [x] The plain HTML browser test includes a Shift-click sort.
- [x] With 10,000 rows in the browser, new rows are visible within 300 ms.

## Comments

- Where the spec is silent: status values outside the Choices are in Text order among themselves (first when descending); what is not a number comes after the numbers; with one sorted column the button's name gives no place.
- Speed: `npm run measure` now times sorting with 25 and with all rows (at most about 20 ms here), which also covers that part of 06.
- Column widths: the headings keep room for the arrows and the place. With a Server source a new page of values can still widen a column, as when paging.
- Shift+Enter and Shift+Space were also tried by hand in Firefox and WebKit; the browser tests run Chromium only.
