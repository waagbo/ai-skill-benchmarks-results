# Data table

Status: ready-for-agent

Sources: `TASK.md`, the images in `reference/`, `GLOSSARY.md` and the decision records in `docs/adr/`. The **Technology**, **Performance**, **Verification contract** and **The orders** sections of `TASK.md` are binding and are not all repeated here. This spec adds the product owner's decisions to them.

## Problem Statement

A **User** working with thousands of rows, such as 10,000 orders, needs to find the few that matter, put them in order and see what lies under each one, without the page becoming slow or losing their place. People who build an **Application** need that same table in plain HTML, React or Blazor, fed from the browser or from their own server, without adopting a grid library or a particular API.

## Solution

One web component, `<data-table>`, with no runtime dependencies, offers **Search**, sorting, **Column filters**, paging and **Nested tables**. A React package and a Blazor package wrap that same component. A demo site shows the same table of orders in all three, with a **Browser source** and a **Server source**, and documents the whole API with live examples.

## User Stories

### Search

1. As a user, I want one search field for all text columns, so that I can find a row without knowing which column holds what I remember.
2. As a user, I want the search to look in an order's shipments and items too, so that I can find an order by a shipment number or a product name.
3. As a user, I want the search to ignore upper and lower case, so that I don't have to type names exactly.
4. As a user, I want the typed text to match anywhere in a value, so that part of a name or number is enough.
5. As a user, I want rows to stay closed when the match is in something nested, so that the search never rearranges what I opened.
6. As a user, I want a nested table I open during a search to show all its rows, so that I see the whole order.

### Sorting

7. As a user, I want to click a heading to sort by that column ascending, again for descending, and a third time for the **Original order**, so that I can order rows and get back.
8. As a user, I want Shift-click on a heading to add that column to the **Sort order**, so that rows equal in the first column are ordered by the next.
9. As a user, I want further Shift-clicks to turn that column descending and then take it out, keeping the others, so that I can adjust the **Sort order** without starting over.
10. As a user, I want a click without Shift to sort by that column alone, so that I can start over quickly.
11. As a user, I want the headings to show which columns are sorted, in which direction and which comes first, so that I know what I am looking at.
12. As a user, I want rows that are equal in every sorted column to keep their **Original order**, so that the result is predictable.
13. As a user, I want text sorted as in English regardless of case, so that Å sits with A, and Ö and Ø with O.
14. As a user, I want rows without a value to come last in both directions, so that empty cells never hide the real values.
15. As a user, I want **status** columns sorted in the order of their **Choices**, so that orders line up by how far they have come.
16. As a user, I want numbers and dates sorted by value, so that the way they are written doesn't affect the order.

### Column filters

17. As a user, I want to filter a text column by contained text, so that I can narrow by one field.
18. As a user, I want to pick one or more **Choices** for a status column, so that I see only those statuses.
19. As a user, I want a from and to range for numbers, including both ends, so that I can narrow by size.
20. As a user, I want a from and to range for dates, including both ends, so that I can narrow by period.
21. As a user, I want to fill in only one end of a range, so that I can ask for "at least" or "up to".
22. As a user, I want a filter to work as soon as I change it, so that I don't need an apply button.
23. As a user, I want Escape or a click elsewhere to close a filter and keep what I entered, so that closing never loses my work.
24. As a user, I want a filtered column's filter button to stand out, so that I can see which columns are narrowed.
25. As a user, I want **Search** and all **Column filters** to apply together, so that each one narrows the result further.

### Active filters

26. As a user, I want the **Active filters** listed above the table with their values, so that I know why rows are missing.
27. As a user, I want to remove one **Active filter** there, so that I don't have to open its column.
28. As a user, I want to clear the search and every filter at once, so that I can start over while keeping my sort order.

### Nested tables

29. As a user, I want to open an order and see its shipments, so that I can check what was sent.
30. As a user, I want to open a shipment and see its items, so that I can check what was in it.
31. As a user, I want no open button on a row with nothing below it, so that I don't open empty tables.
32. As a user, I want several rows open at once, so that I can compare them.
33. As a user, I want a row I opened to stay open through sorting, filtering and paging, so that it is still open when I come back.
34. As a user, I want each **Nested table** to sort on its own, by one or several columns, so that sorting one doesn't disturb another or move me to another page.
35. As a user, I want **Nested tables** to have no search, filters or paging, so that they stay simple to read.

### Column types

36. As a user, I want numbers grouped, with fitting decimals and right-aligned, so that I can compare them at a glance.
37. As a user, I want dates written like "18 Jul 2026", so that day and month can't be confused.
38. As a user, I want a status shown as a coloured dot with its name, so that colour is never the only clue.
39. As a user, I want a missing value shown as "–", so that it doesn't look like a fault.
40. As a user, I want text from the data shown as text even when it looks like markup, so that names appear as written and nothing in the data can run.

### Paging

41. As a user, I want to go to the first, previous, next and last page, so that I can move through the result.
42. As a user, I want 10, 25, 50, 100 or all rows per page, so that I choose how much I see.
43. As a user, I want to see which rows are shown and how many match, so that I know the size of the result.
44. As a user, I want buttons that lead nowhere to be disabled, so that I know where I am.
45. As a user, I want to return to the first page after changing the search, a filter, the sort order or the page size, so that I see the start of the new result.

### States

46. As a user, I want to see that rows are loading, so that I know to wait.
47. As a user, I want to be told when nothing matches, so that an empty table isn't mistaken for a fault.
48. As a user, I want to be told when the server can't be reached, and to try again, so that a passing problem doesn't force a reload.
49. As a user, I want the table to show only what belongs to my current choices, so that a late reply never misleads me.

### Keyboard, screen readers and layout

50. As a keyboard user, I want every action reachable with Tab and the usual keys, so that I never need a mouse.
51. As a keyboard user, I want to scroll the rows with the arrow and page keys, so that I can read a long page.
52. As a keyboard user, I want Shift+Enter or Shift+Space on a sort button to do what Shift-click does, so that I can sort by several columns without a mouse.
53. As a screen reader user, I want to hear each sorted column's direction and place in the **Sort order**, so that I understand how the rows are ordered.
54. As a keyboard user, I want focus to stay in a sensible place after sorting, filtering or closing something, so that I don't start over.
55. As a screen reader user, I want headings, sort order and buttons clearly named, so that I understand the table.
56. As a screen reader user, I want to be told how many rows match and when the state changes, so that I know what my action did.
57. As a screen reader user, I want each row's position and the total announced even when only part of a long page is drawn, so that I know where I am.
58. As a user, I want headings to stay visible while I scroll, so that I know what each column is.
59. As a user with a narrow window, I want the table to scroll sideways, so that it doesn't break apart.

### Speed

60. As a user with 10,000 rows, I want sorting, searching and filtering to show new rows at once, so that the table keeps up with me.
61. As a user, I want all 10,000 rows on one page to stay quick to change to, sort and filter, so that "all" is usable.
62. As a user, I want rows to appear quickly after jumping anywhere in a long page, so that I don't scroll into blank space.

### Appearance

63. As a user, I want the table to follow my operating system's light or dark setting, so that it is comfortable to read.
64. As an application developer, I want to choose light or dark myself, so that the table matches my application.
65. As an application developer, I want to change colours with CSS custom properties, so that the table fits my design.
66. As an application developer, I want to set the **Format language** for numbers and dates, so that they are written the way my users expect.

### Using the table in an application

67. As a plain HTML developer, I want to load one ES module and set columns and rows, so that the table works without a build step.
68. As a React developer, I want a typed component in one npm package, so that it behaves like any React component.
69. As a Blazor developer, I want a typed Razor component in a NuGet package that works in WebAssembly, so that I write only C#.
70. As an application developer, I want to define each column's field, heading and type, so that values are formatted and filtered correctly.
71. As an application developer, I want to describe up to two levels of **Nested tables**, so that I can show data under a row.
72. As an application developer, I want to hand the table all rows, so that it does the searching, filtering, sorting and paging for me.
73. As an application developer, I want to supply the function that fetches a page, so that the table works with my server and my API.
74. As an application developer, I want that function to receive all the current choices and a way to cancel, so that my server can answer and stale requests can stop.
75. As an application developer, I want to ask the table to reload, so that it shows changed data.
76. As an application developer with a **Browser source**, I want to report that my own fetch failed, so that the user gets the error state and can try again.
77. As an application developer, I want to say which field identifies a row, so that open rows are remembered.
78. As an application developer, I want the component to bring no runtime dependencies, so that it adds no weight or conflicts.
79. As an application developer, I want one documentation page with installation for all three, the whole API and live examples, so that I can get started without reading the source.
80. As an application developer, I want a demo for each of the three with both sources, so that I can compare and copy.
81. As a maintainer, I want `npm ci`, `npm run build` and `npm start` to be all it takes, so that setting up is trivial.

## Implementation Decisions

### Beyond or sharper than `TASK.md`

- **Search** covers the text columns of the **Nested tables** as well as those of the row.
- The table has a light and a dark theme.
- The **Application** can set the **Format language**.
- Sorting rules for text, **Empty values** and **status** columns are fixed as below.
- Rows can be sorted by several columns.

### Modules

- **Query logic.** Pure, with no DOM. Takes rows, column definitions (including nested ones) and a query. Returns the rows of one page and the total. It owns search, filters, sort, paging, **Text order** and **Empty values**, and also sorts **Nested tables**.
- **The element.** Owns the user's choices and the open rows, drawing, keyboard and screen reader behaviour, states and themes. It gets rows through one interface (query in, page and total out) with two implementations: the query logic over supplied rows, with no waiting, and the application's function.
- **React package** and **Blazor package.** Thin wrappers over the element. Neither draws a table.
- **Demo site.** Serves the documentation, the three demos, `/data-table.js` and a simple JSON API.

### API of the element

The basic use in `TASK.md` works exactly as written. Names follow the habits of each platform.

- `columns`: each has `field`, `header` and `type`: `text` (default), `number`, `date` or `status`. A number column can set its decimals (Total and Price 2, Weight 1, Quantity 0). A status column lists its **Choices** (value, label, colour). Their order is the order in the filter and the order the column sorts in. A value outside the list is shown as it is and sorts after the **Choices**.
- `nested`: which field of a row holds the nested rows, their columns, and optionally the same again for the level below.
- `rows`: **Browser source**. Never set means loading. An empty list means nothing found.
- `error` and a `retry` event: for an application whose own fetch of `rows` failed.
- `loadRows`: **Server source** (ADR 0001). Receives the query and an abort signal and resolves to the page's `rows` and the `total`. A rejection shows the error state, and "Try again" repeats the same query. When set, `rows` is ignored.
- `reload()`: fetches or computes again with the current choices.
- `rowId`: the field that identifies a row, `id` by default. Used for `data-row-id` and for keeping rows open. A **Server source** needs it. Without it, a **Browser source** identifies the row object.
- `locale`: the **Format language**. Without it, numbers and dates look as in the images.
- `theme`: `light` or `dark`. Without it, the table follows the operating system.
- CSS custom properties for the colours and for the height of the scrolling area.

A query holds: the search text; one entry per **Active filter** (text: contained text; status: chosen values; number and date: from, to or both, dates as year-month-day); the **Sort order** as a list of field and direction, first column first, empty for the **Original order**; the page, counted from 1; and the page size, a number or `all`.

A date value is a calendar date written year-month-day. Any time part is ignored and no time zone conversion happens.

### Matching and ordering rules

These must be identical in the query logic and in the demo server.

- **Search:** spaces at the ends are removed. The text must appear within a single value of a text column of the row or of any row nested under it. Only case is ignored: accents matter, words are not split, and status values are not searched.
- **Text filter:** the same rule, on that column only.
- **Choices filter:** the value is one of those chosen. Nothing chosen means no filter.
- **Range:** both ends included, either may be left out, and a from above the to matches nothing.
- An **Empty value** matches no filter on its column.
- **Search** and all filters must all match.
- **Sorting:** by one or several columns, each with its own direction. A later column decides only between rows that are equal in all earlier ones. Rows equal in all of them keep the **Original order**, so descending is not ascending reversed. In every column, **Empty values** come last in both directions.
- **Text order** (ADR 0002): as in English, ignoring case, whatever the **Format language**.

### Behaviour

- The sort button is the heading's name with its arrows, so clicking the name sorts. A click on a sort button without Shift sorts by that column alone. If it was already the only sorted column, it moves on: ascending, descending, **Original order**. Otherwise it starts at ascending.
- A click with Shift changes only that column. An unsorted column is added last, ascending. An ascending one turns descending in the same place. A descending one is taken out, and those after it move up. Shift+Enter and Shift+Space do the same, and Shift-clicking selects no text.
- A sorted heading shows its direction and, when several columns are sorted, its place: 1, 2, 3. Column widths don't shift when this appears.
- Every sorted heading has `aria-sort`, as the contract in `TASK.md` says, although ARIA advises it on one heading only. The sort button's accessible name also gives the direction and place.
- **Nested tables** sort the same way, each with its own **Sort order**.
- While loading or after an error, no old rows are shown. The page information shows the position and total only when the total is known for the current search and filters; `data-total` is set only then.
- With a **Server source**, typing shows loading at once, the request waits for a short pause, and only the reply to the latest request is used.
- New rows from the application keep the user's choices and open rows, and stay on the current page or the last one that exists.
- One filter panel is open at a time. Closing it returns focus to its button.
- "Clear all" appears when there is a search or an **Active filter**.
- **Active filters** read like `Customer: “berg”`, `Status: Shipped, Delivered` and `Total: 5,000.00 – 20,000.00`. A range with one end reads "from …" or "up to …".

### Drawing, speed and accessibility

- The rows scroll inside the table under headings that stay visible.
- To meet the limits, a long page draws only the rows near the visible area. The total and each row's number are still exposed to screen readers, the row holding focus stays drawn, and column widths don't shift while scrolling, sorting or paging. The method may change as long as the limits in `TASK.md` are met. The product owner has no preference on it.
- It is an ordinary table with buttons and fields, used with Tab, not a spreadsheet-style grid.
- State changes and result counts are announced. A **Nested table** is named after its parent row.

### React package

- Named `data-table-react`, with props that match the element's properties and a ref that gives access to `reload()`.
- A load function that is a new function on every render must not cause a new request. Columns written inline must not reset the user's choices.
- Installing the one package is enough. Loading the component twice on a page is harmless, and importing the package outside a browser does not fail.

### Blazor package

- Named `DataTable.Blazor`, with a `DataTable` component generic over the row type, as in the documentation image.
- Parameters match the element's properties. The load function is a C# delegate that takes the query and a cancellation token.
- Rows cross to the component with camel-case names, and column fields are named the same way, so `nameof` works. Enum values cross as their names.
- Rows are sent again only for a new collection or a reload, not on every render.
- The package carries the web component, so an application adds nothing else.

### Demo site

- The JSON API, under `/api/`, has one request for all orders and one that takes a query and returns a page and total, with nested rows included.
- The demo server implements the matching and ordering rules in C#. That code belongs to the demo, not to the packages.
- The build generates the orders with the unchanged generator. Neither they nor any other build output is committed.
- Build and start need only Node.js 22 and the .NET 10 SDK, with no extra .NET workload. Packages are built, not published.
- The documentation has side navigation and these sections: Getting started, Live example, Columns, Nested tables, Rows from a server, Colours and theme, API, and links to the demos.
- The documentation and demo pages follow light and dark too.

### Appearance

Follow the layout and information in the images, not pixel by pixel. No mockups are needed. The dark colours are the implementer's to design. Status colours as in the images: New grey, Packed purple, Shipped blue, Delivered green, Returned orange. The weight column is headed "Weight (kg)". September is written "Sep", although British English formatting can give "Sept".

## Testing Decisions

A good test checks what a user or an application can observe: which rows come back, in which order and with what total, or what the page shows. It does not look at internal state, private functions or page structure beyond the `data-testid` contract and accessible names. Keep the tests few and easy to maintain.

There are two seams, both agreed with the product owner.

1. **The query logic.** Unit tests for sorting (including by several columns), filtering (including search into nested rows) and paging. A set of queries over the full orders is also sent to the demo server, and the replies are compared with the query logic's results, so that both sources give the same rows in the same order.
2. **The running demo site in a real browser.** At least one test each that the React version and the Blazor version work with the component, plus one for plain HTML, which includes a Shift-click sort. Together they use both sources.

One case from the images: searching "berg", with Status Shipped and Delivered and Total 5,000 to 20,000, sorted by Total descending, gives 246 rows, starting ORD-06499, ORD-06340, ORD-01086, ORD-00749.

The speed limits are measured by a separate script against the running demo, run on demand.

The tools are the implementer's choice and must add no step to build or start. There is no prior art, since the repository has no code yet. No separate C# test project.

## Out of Scope

- Application-supplied content in cells, such as links or buttons.
- Translations and right-to-left layout.
- Publishing the packages.
- Layouts designed for phones.
- Old browsers and polyfills. Current Chrome, Edge, Firefox and Safari only.
- Highlighting matches, fuzzy or accent-insensitive search, and opening rows automatically.
- Search, filters or paging in **Nested tables**, and loading nested rows on open.
- Remembering choices across page loads.
- Selecting, editing or exporting rows, and resizing, reordering or hiding columns.

## Further Notes

- If the technology in `TASK.md` is not followed, say where and why in the final message.
- Drawing only some rows means the browser's Ctrl+F and printing cover only those. The product owner was told this. Consider a decision record once the method is chosen.
- `TASK.md` describes sorting by one column. A click without Shift behaves as it says. Touch screens have no Shift, so only one column can be sorted there.
- A row can match the search through something nested, with nothing visible showing why. This is accepted.
- In the data, 6,043 orders have no Delivered date, 3,987 have no shipments, and the customer name of 40 orders contains markup. All orders together are about 4.7 MB of JSON.
