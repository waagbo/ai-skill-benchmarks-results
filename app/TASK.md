# Data table

Build a table component for web applications, from the ground up and as a web component. The same component has to be ready to use in plain HTML, in React and in Blazor. An HTML page documents it.

The images in `reference/` show the intended result:

- `reference/table.png`: the table with a sort order and filters
- `reference/table-annotated.png`: the same table with the most important parts numbered
- `reference/filter.png`: the filters of the columns
- `reference/nested.png`: a row with both levels of nested tables open
- `reference/states.png`: loading, nothing found, and an error
- `reference/documentation.png`: the documentation page

## Technology

| Part | Requirement |
| --- | --- |
| Component | A custom element, `<data-table>`, written in TypeScript in strict mode with the standard APIs of the browser |
| React version | An npm package for React 19, with types |
| Blazor version | A Razor class library for .NET 10, as a NuGet package. It has to work in Blazor WebAssembly |
| Demo site | ASP.NET Core on .NET 10 |

- Build the table yourself: no table or grid library, no framework for web components, no component library and no CSS framework. The component has no dependencies at runtime.
- The React version and the Blazor version use the web component. They do not build the table a second time.
- The tools for building and testing are your choice.

If you deviate from this, say where and why in your final message.

## Features

Numbers 1 to 7 match the callouts in `reference/table-annotated.png`.

1. **Search.** One field searches all text columns and ignores upper and lower case.
2. **Sorting.** Clicking a column heading sorts ascending, a second click sorts descending, and a third click brings back the original order. Rows with the same value keep their original order. The heading shows the sort order.
3. **Column filters.** Each column has a filter that fits its type: text it contains, one or more choices from a list, or a range from and to for numbers and dates, where both ends belong to the range. A filter works at once, without a button to apply it, and Escape closes it. Search and filters of several columns work together: a row has to match all of them.
4. **Active filters.** The active filters are shown above the table. Each can be removed there, and all of them at once.
5. **Nested tables.** A row can open to show a nested table, and a row in that table can open to show another one. That makes two levels below the main table. A row without anything below it has nothing to open. Nested tables can be sorted like the main table, and have no search, filters or paging.
6. **Column types.** Text, number, date and status are formatted to fit their type. Colour is never the only way to tell a status.
7. **Paging.** Users can go to the next, previous, first and last page, and choose 10, 25, 50, 100 or all rows per page. After a change to the search, a filter, the sort order or the number of rows per page, the table shows the first page.
8. **Two data sources.** In the browser: the table gets all rows and does the sorting, filtering and paging itself. On the server: the table asks for one page at a time, and the server does the sorting, filtering and paging. Both give the same rows in the same order for the same choices.
9. **States.** The table shows when it is loading, when nothing was found, and when the server could not be reached. After an error, users can try again. What the table shows always belongs to the current search, filters, sort order and page.
10. **Keyboard and screen readers.** Everything works without a mouse, and the table is understandable with a screen reader. The headings stay visible while scrolling.
11. **Documentation.** An HTML page explains how to install and use the component in plain HTML, React and Blazor, and describes the whole API. It has live examples.

## Performance

With 10,000 rows in the browser, on an ordinary laptop:

| What | At most |
| --- | --- |
| New rows are visible after sorting, searching or filtering, including any delay while typing | 300 ms |
| The same with all 10,000 rows on one page | 300 ms |
| Changing to all 10,000 rows on one page | 500 ms |
| Rows are visible after jumping to any position while scrolling through all 10,000 rows | 200 ms |

## Verification contract

An automated check runs against the finished demo site, so these points have to match exactly.

- `npm ci` and `npm run build` build everything, including the .NET projects and both packages. `npm start` then starts the demo site. No other step is needed on a machine with Node.js 22 and the .NET 10 SDK.
- Output of the build is not committed.
- The demo site answers on `http://localhost:5090` with these addresses:

| Address | Content |
| --- | --- |
| `/` | The documentation |
| `/demo/html`, `/demo/react`, `/demo/blazor` | The same table with orders, in plain HTML, in React and in Blazor WebAssembly |
| `/data-table.js` | The web component as one ES module. Loading it defines `<data-table>` |

- `/demo/…?source=browser` has all orders in the browser. `/demo/…?source=server` gets one page at a time from the server. Without `source`, it is `browser`.
- The basic use of the component is as follows. The rest of the API is for you to design.

```js
const table = document.querySelector('data-table');
table.columns = [
  { field: 'name', header: 'Name' },
  { field: 'price', header: 'Price', type: 'number' },
];
table.rows = [
  { name: 'Desk lamp', price: 349 },
  { name: 'Notebook', price: 49 },
];
```

- If the component has a shadow root, it is open.
- These elements carry a `data-testid`. For a field, it is on the native `<input>` or `<select>`. The level is `0` in the main table, `1` in the first nested table and `2` in the second.

| `data-testid` | Element |
| --- | --- |
| `search` | The search field |
| `header` | Each column heading. Also has `data-field`, `data-level` and, for a sorted column, `aria-sort` |
| `sort-button` | Inside a heading: sorts by this column |
| `filter-button` | Inside a heading: opens the filter of this column |
| `filter-panel` | The open filter. Only there while it is open |
| `filter-text` | In a text filter: the text |
| `filter-option` | In a filter with choices: one per choice. Also has `data-value`. A click selects it or clears it |
| `filter-from`, `filter-to` | In a filter for numbers or dates: the two ends |
| `filter-clear` | Above the table: removes the search text and all filters |
| `row` | Each row. Also has `data-level` and `data-row-id` with the number of the order, shipment or item |
| `cell` | Each cell. Also has `data-field` |
| `open-button` | In a row with something below it: opens and closes the nested table |
| `page-info` | Which rows are shown, and of how many. Also has `data-total` with the number of rows that match the filters |
| `page-first`, `page-previous`, `page-next`, `page-last` | The buttons for paging |
| `page-size` | A native `<select>` with the values `10`, `25`, `50`, `100` and `all` |
| `table-loading`, `table-empty`, `table-error` | The three states. Each is only there while it applies |
| `table-retry` | In `table-error`: tries again |

### The orders

`node data/generate.mjs` writes `data/orders.json` with 10,000 orders. Use this data unchanged in all demos. At the start, the table shows the orders as they are in the file, with 25 rows per page.

| Table | Columns, with the field and the type |
| --- | --- |
| Orders | Order (`id`, text), Customer (`customer`, text), Country (`country`, text), Status (`status`, choices), Ordered (`ordered`, date), Delivered (`delivered`, date), Total (`total`, number) |
| Shipments of an order | Shipment (`id`, text), Carrier (`carrier`, text), Sent (`sent`, date), Weight (`weight`, number) |
| Items of a shipment | Item (`id`, text), Product (`product`, text), Quantity (`quantity`, number), Price (`price`, number) |
