# Data table

A table component that applications put in their pages so that users can find, sort and page through rows.

## Language

### People

**Application**:
The software that puts the table in a page and decides its columns, rows and appearance.
_Avoid_: Host, consumer, integrator, client

**User**:
The person who works with the table in a browser.
_Avoid_: Visitor, end user

### Tables and columns

**Main table**:
The outermost table, the only one with **Search**, **Column filters** and paging.
_Avoid_: Root table, parent table

**Nested table**:
A table shown under an **Open row**. There are at most two levels of them below the **Main table**.
_Avoid_: Sub-table, child grid, detail table

**Open row**:
A row whose **Nested table** is shown. It stays open until the **User** closes it.
_Avoid_: Expanded row

**Column type**:
Text, number, date or status. It decides how a column's values are formatted, filtered and sorted.

**Choice**:
One of the fixed values a status column can hold. The **Choices** have an order of their own, which is also how the column sorts.
_Avoid_: Option, enum value

### Finding rows

**Search**:
One text that keeps the rows of the **Main table** where it appears in a text column of the row, or of anything in its **Nested tables**. Upper and lower case are ignored, and nothing else is.
_Avoid_: Global filter, quick filter

**Column filter**:
A condition on one column of the **Main table**: contained text, one or more **Choices**, or a range that includes both its ends.

**Active filter**:
A **Column filter** that currently has a condition. **Search** is not one.
_Avoid_: Applied filter

### Ordering

**Sort order**:
The columns that rows are sorted by, each ascending or descending. The first decides, and each later one only between rows still equal. With no columns, rows are in **Original order**.
_Avoid_: Sort priority, sorting

**Original order**:
The order in which the rows were supplied. Rows that sort as equal keep it.
_Avoid_: Default sort, natural order

**Text order**:
How text is compared when sorting: as in English and ignoring case, whatever the **Format language**. Å sorts with A, and Ö and Ø with O.

**Empty value**:
A column in which a row has no value. Such rows sort last, both ascending and descending.
_Avoid_: Null, blank

### Where rows come from

**Browser source**:
The table is given all rows, and searches, filters, sorts and pages them itself.
_Avoid_: Client-side mode

**Server source**:
The **Application** fetches one page at a time, and its server searches, filters, sorts and pages. It gives the same rows in the same order as a **Browser source**.
_Avoid_: Remote mode, server-side mode

**Format language**:
The language whose conventions numbers and dates are written in, set by the **Application**. The table's own texts stay in English.
