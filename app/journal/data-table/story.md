# Story: Data table

Status: done
Category: enhancement

## Story

Developers who build in plain HTML, React or Blazor get one table component, `<data-table>`, with search, sorting, column filters, paging and two levels of nested tables. It takes rows in the browser or a page at a time from a server, and behaves the same in all three. A documentation page and demos with 10,000 orders show how to use it, so that nobody has to build or learn a second table.

## Functional Requirements

`TASK.md` is part of this story: its features, performance limits and verification contract apply as written, and `reference/` shows the intended look. The rules below add to them and settle what they leave open.

### Columns and formats

- The column types are text, number, date and status (a list of choices).
- Without a locale set by the application, dates read `13 Mar 2026` (September is `Sep`) and numbers `5,000.00`, whatever the browser's language.
- An application can set a locale, which formats numbers and dates in cells, active filters and page info. Texts stay English.
- The date filter fields follow the browser's own format.
- Total and Price have two decimals, Weight one and Quantity none. The weight column is headed "Weight (kg)".
- Numbers are aligned to the right.
- A date shows the same day in every time zone.
- A missing value shows as `–`.
- A status shows its name beside a dot: New grey, Packed purple, Shipped blue, Delivered green, Returned orange.
- A value with markup, such as `Fish <b>&</b> Chips`, shows as written.
- A cell is one line, and text too long for its column ends in "…".

### Search

- Search finds an order when the whole typed text appears anywhere in one of these: Order, Customer, Country, or any of its Shipment, Carrier, Item or Product values.
- Case is ignored and accents are not: `östberg` finds Östberg, `ostberg` does not.
- Statuses, numbers and dates are not searched.
- With the demo orders, `lamp` finds 2,319 orders and `book` finds 3,292.
- A match inside a shipment or item opens no row.
- An opened row shows all its shipments and items, matching or not.

### Sorting

- A click on a heading without Shift sorts by that column alone, with the three steps in `TASK.md`: ascending, descending, original order.
- A click on one of several sorted columns, without Shift, sorts by that column alone, ascending.
- Shift-click on a column outside the sort order adds it last, ascending.
- Shift-click on a column in the sort order turns it from ascending to descending, in the same place. The next Shift-click removes it.
- Shift with Enter or Space on a sort button does the same as Shift-click.
- Any number of columns can be in the sort order.
- A later column orders only the rows that are equal in all the earlier ones.
- With two or more columns sorted, each of their headings shows its place: 1, 2, 3.
- Every sorted heading has its direction in `aria-sort`, and a screen reader is also told its place.
- Rows equal in every sorted column keep their original order, also when descending.
- In each sorted column, rows without a value come last, both ascending and descending.
- Text sorts without regard to case, with Å beside A, and Ö and Ø beside O: Aalto, Åsgård, Bakker, Berg, de Vries, …, Møller, Nordby, Östberg, Schäfer.
- Status sorts New, Packed, Shipped, Delivered, Returned, the order in which the column lists its choices.

### Column filters and active filters

- A text filter finds its text anywhere in the value, ignoring case but not accents.
- A status filter keeps rows that have any of the chosen statuses.
- A range includes both ends, and one end alone is enough.
- A range with From above To finds nothing.
- A row without a value matches no range.
- One filter is open at a time. Escape or a click outside closes it, and the filter stays in effect.
- The filter button of a column with an active filter is highlighted.
- Active filters read like `Customer: “berg”`, `Status: Shipped, Delivered` and `Total: 5,000.00 – 20,000.00`. The search is not listed among them.
- "Clear all" shows when there is a search or a filter. It removes both and keeps the sort order and rows per page.
- Search `berg`, Status Shipped and Delivered, and Total 5,000 to 20,000, sorted by Total descending, gives 246 orders with ORD-06499 first.

### Nested tables

- Several rows can be open at once.
- An open row stays open through search, filtering, sorting, paging and a change of rows per page, and is still open when you come back to it.
- Its nested tables keep their open rows and sort order in the same way.
- Each nested table has its own sort order, and sorts by several columns as the main table does.

### Paging

- Page info reads like `1–25 of 10,000`, and `0–0 of 0` when nothing is found.
- Paging buttons that lead nowhere are disabled.

### Reading and setting the view

- The table stores nothing: a reload starts without search, filters, sorting, chosen page or open rows.
- An application can read and set the search text, filters, sort order, page and rows per page.
- The sort order it reads and sets is a list of columns and directions, the first column first.
- The table tells the application when the user changes one of these, not when the application does.
- Setting a page past the end shows the last page.
- When the application replaces the rows, search, filters, sort order, open rows and page stay. With too few rows for that page, the last page shows.

### Server rows, loading and errors

- A server page brings its orders' shipments and items, so opening a row makes no request.
- While rows load, no rows from an earlier search, filter, sort order or page are shown.
- A late answer to an earlier request never replaces a newer one.
- A failed connection, an error from the server, or no answer within 10 seconds shows the error with "Try again". There is no automatic retry.
- The state texts are those in `reference/states.png`.
- While loading and after an error, page info shows a total only if it belongs to the current search and filters.
- With `source=browser`, the demos also show loading and error while they fetch all orders.

### Screen, keyboard and theme

- Rows scroll inside the table, between headings that stay visible and the paging controls.
- Columns keep their widths while the user scrolls, sorts, filters and pages.
- Desktop comes first. In a narrow space the table scrolls sideways.
- Tab moves between the controls, and the scrolling area can be scrolled with the keyboard.
- A screen reader can tell column names, sort order and whether a row is open.
- A screen reader is told about loading, errors, and how many rows match after a change.
- The table follows the operating system's light or dark setting, and an application can choose either.
- Applications can change the colours with CSS custom properties.
- The documentation and demo pages follow the operating system's setting.

### Access

- There is no sign-in: anyone who reaches the demo can read all orders.
- The demo server refuses bad input with a short message and no internal details.
- Bad input includes unknown columns, the same column twice in a sort order, wrong kinds of value, a negative page, and rows per page other than 10, 25, 50, 100 or all.
- Search and text filters take at most 200 characters, and the server refuses longer ones.

### Documentation

- `/` has the sections in `reference/documentation.png`, with links to the three demos.
- It explains installation and use in plain HTML, React and Blazor.
- Its API section covers every property, event, CSS custom property, React prop and Blazor parameter.
- Its examples run on the page.

### What to build first

`npm ci`, `npm run build` and `npm start`, then `/demo/html` shows the first 25 of 10,000 orders. Sort them by Total and go to the next page.

### Not in this version

- Sign-in or an audit record.
- Saving the view, or putting it in the address.
- Translations or right-to-left.
- Custom cell content or more column types.
- Highlighted, fuzzy or accent-insensitive search.
- Adding a sort column without a keyboard, such as on a touch screen.
- Row selection, editing, export, or resizing, moving or hiding columns.
- Arrow-key movement between cells, or a card layout for phones.
- Anything else that neither `TASK.md` nor a rule above asks for.

## Technical Requirements

The stack and tools are decided in `docs/adr/0001-tech-stack.md`. `TASK.md` fixes the technology, commands, addresses, `data-testid`s, columns and data.

### Build and test

- `npm run typecheck` checks all types, and `npm test` runs every test.
- `npm run build` writes `data/orders.json`, which is not committed.
- Each of the four performance limits in `TASK.md` has a test.
- The final report says where the build deviates from `TASK.md`, and why.

### Packages and API

- As in `reference/documentation.png`, the React package is `data-table-react` with `DataTable`, and the Blazor package is `DataTable.Blazor` with `<DataTable TRow="…">`.
- The rest of the API is the builder's to design.
- Open rows are tracked by the row's `id`. Rows without one, as in the basic example in `TASK.md`, still work.

### Text comparison

- TypeScript and C# share one rule and use no locale-aware comparison.
- Search and filters compare lower-cased text.
- Sorting compares lower-cased text by character code, after removing accents (Unicode NFD without combining marks) and reading `ø` as `o`.

### Performance and server

- How the limits are met is the builder's choice, such as drawing only the rows near view.
- A page of up to 100 rows has all its rows in the document.
- The demo server answers bad input with status 400.
