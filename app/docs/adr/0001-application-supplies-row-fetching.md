# The application supplies how rows are fetched

Applications have different servers, so the table must not depend on one particular API. With a **Server source**, the application gives the table a function that takes the current search, filters, sort order and page, and returns that page of rows and the total.

## Considered Options

A URL that the table calls with a fixed query format. It is less work to set up in plain HTML, but every server would have to adopt that format.
