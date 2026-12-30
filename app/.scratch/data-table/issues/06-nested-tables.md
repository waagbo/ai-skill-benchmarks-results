# 06: Nested tables

Part of the [Data table spec](../spec.md).

**What to build:** A user opens an order to see its shipments and a shipment to see its items, sorts those, and finds them still open later. It works in all three demos and both sources.

**Blocked by:** 04, 05

**Status:** resolved

- [x] `nested` describes up to two levels, also as a React prop and a Blazor parameter. Nested rows arrive with their page.
- [x] `open-button` appears only in a row with something below it. It opens and closes from the keyboard too, and screen readers are told which it is.
- [x] Several rows can be open at once.
- [x] Nested columns are those in `TASK.md`, with the weight headed "Weight (kg)". `header` and `row` have `data-level` 0, 1 and 2, and each row its `data-row-id`.
- [x] Each **Nested table** sorts like the main table, on its own, without moving the main table's page. It has no search, filters or paging.
- [x] Open rows, and the sort order inside them, survive sorting and paging, matched by `rowId`.
- [x] Each **Nested table** is named after its parent row.
- [x] With all rows on one page, rows of different heights scroll correctly, both sources work and the limits of ticket 04 still hold.
- [x] Sorting 10,000 rows on one page takes at most 300 ms, and the speed script measures sorting with 25 rows and with all.

## Comments

- `nested` is `{ field, columns, nested? }`; in Blazor it is the `Nested` parameter, of type `NestedTable`. A third level is ignored.
- A Nested table and the open button of its parent row are named from the parent's first column, such as "Order ORD-00002".
- Closing a row forgets what was open and sorted inside it. Neither the spec nor `TASK.md` says which it should be.
- Verified by `test/browser/nested.spec.ts` (all three demos, both sources) and `npm run measure`, which now opens some rows before it measures.
