# A long page draws only the rows near the visible area

With all 10,000 rows on one page, the table must change to it within 500 ms and show rows within 200 ms of a jump. A page of more than 100 rows therefore has only the rows near the visible area in the document, with empty space standing in for the others. The browser's Ctrl+F and printing cover only the drawn rows of such a page, as the product owner was told. Shorter pages are drawn in full.

## Considered Options

- Every row in the document keeps Ctrl+F and printing. Merely creating 10,000 rows of plain text cells took 320 ms on the development machine, which leaves too little of the 500 ms on an ordinary laptop, and sorting and filtering have 300 ms.
- `content-visibility` would keep the rows findable, but it has no effect on table rows, and the table is an ordinary `<table>`.

## Consequences

- Rows are measured as they are drawn, so they may differ widely in height, as with **Open rows**.
- Screen readers get the total and each row's number from `aria-rowcount` and `aria-rowindex`. Their own table commands reach only drawn rows.
- Column widths cannot follow from the drawn rows, so the widest values of each column are kept in the table, out of sight.
