# 09: Number and date ranges

Part of the [Data table spec](../spec.md).

**What to build:** A user narrows numbers and dates with a from and a to, in all three demos and both sources.

**Blocked by:** 08

**Status:** resolved

- [x] Number and date columns have a filter with native inputs, `filter-from` and `filter-to`, that works at once.
- [x] Both ends are included, either may be left out, and a from above the to matches nothing.
- [x] An **Empty value** never matches a range.
- [x] **Active filters** read like `Total: 5,000.00 – 20,000.00`, or "from …" or "up to …" with one end. They can be removed, also by "Clear all".
- [x] The query carries from and to, with dates as year-month-day, and the demo server applies the same rules.
- [x] Unit tests cover ranges, and the comparison test with the server includes them.
- [x] In both sources, searching "berg" with Status Shipped and Delivered and Total 5,000 to 20,000, sorted by Total descending, gives 246 rows, starting ORD-06499, ORD-06340, ORD-01086, ORD-00749.
- [x] With 10,000 rows in the browser, new rows are visible within 300 ms, delay included, with 25 rows and with all.

## Comments

- In the query, `from` and `to` are numbers for a number column and `YYYY-MM-DD` text for a date column. The C# `Filter` has
  them as `string?` for both, and writes a number back as a JSON number.
- Date fields take years of four digits at most. Dates in years below 100, which show while a year is being typed, are no
  longer written as 19xx.
- The speed limits were measured with `npm run measure` on the development machine: range changes took at most 21 ms.
