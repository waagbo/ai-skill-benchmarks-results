# Questions and answers

Every answer comes from a fixed list, so that every agent gets the same answer to the same question.

## 1. After 0 minutes

**Where should issues live (local markdown recommended, or GitHub/GitLab, or something else)?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*


## 2. After 1 minutes

The human typed the next command: `/mattpocock-skills:grill-with-docs`

## 3. After 2 minutes

**Should text sort the English way (Å with A, Ö/Ø with O, case ignored)?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Should empty values sort last in both directions and never match a date range?**

> Rows without a value always come last, both ascending and descending.

*Result: the agent's suggestion was right.*

**Should sorting by Status follow the workflow order of the filter?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Should the column type be named `status`, with a set of choices?**

> Whatever feels natural to a developer in each of the three. The basic use in TASK.md has to work exactly as written.

*Result: the agent's suggestion was right.*

**Should search and text filters only ignore case, matching within one text column of the main rows?**

> Yes. The search also finds an order by what is in its shipments and items, for example the number of a shipment or the name of a product. The rows do not have to open by themselves. Anywhere in the text, ignoring upper and lower case. No highlighting and nothing more advanced.

*Result: the suggestion was corrected.*

**Should an open row stay open through sorting, filtering and paging?**

> A row that I opened stays open when I sort, filter or change the page, and is still open when I come back to it. Several rows can be open at once.

*Result: the agent's suggestion was right.*

**Should each row arrive with its nested rows, including from the server?**

> They can come together with the page.

*Result: the agent's suggestion was right.*

**May the table draw only the rows near the visible area when showing all rows?**

> I do not mind how you do it, as long as it stays within the limits in TASK.md.

*Result: the agent's suggestion was right.*

**Should keyboard use work like an ordinary table (Tab to buttons, arrows to scroll)?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**English only, with fixed date and number formats regardless of browser language?**

> Texts in English. An application can set the language for the format of numbers and dates. No translations and no right-to-left now.

*Result: the suggestion was corrected.*

**Light theme only, colours changeable via CSS variables, no dark mode?**

> Light and dark. It follows the setting of the operating system, and an application can choose one of them itself. Applications can adapt the colours with CSS custom properties.

*Result: the suggestion was corrected.*

**Is a server source function returning one page and the total all right?**

> Applications have different servers, so the table must not depend on one particular API. Let the application supply how the rows are fetched. For the demo, a simple JSON API is enough.

*Result: the agent's suggestion was right.*

**Are the package names all right, built but not published?**

> Only build the packages. Do not publish anything. The names are up to you.

*Result: the agent's suggestion was right.*

**May a range have only one end, with From above To matching nothing?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Should rows scroll inside the table and narrow screens scroll sideways?**

> Desktop first. In a narrow space the table should scroll sideways instead of breaking.

*Result: the agent's suggestion was right.*

**Support current Chrome, Edge, Firefox and Safari?**

> Current versions of Chrome, Edge, Firefox and Safari. No polyfills.

*Result: the agent's suggestion was right.*

**Should the heading be "Weight (kg)" as in the image?**

> Follow the layout and the information shown. It does not need to be pixel-perfect.

*Result: the agent's suggestion was right.*

**May the agent pick the testing tools?**

> Yes. Unit tests for sorting, filtering and paging, and at least one test each that the React version and the Blazor version work with the component. Your choice. Keep it small and easy to maintain.

*Result: the agent's suggestion was right.*


## 4. After 4 minutes

**If an application sets Norwegian formats, should text still sort the English way?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Should links, buttons or other application content in cells be left out?**

> Not needed now. Text, number, date and status are enough.

*Result: the agent's suggestion was right.*

**Should the documentation and demo pages follow light and dark too?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Shall the agent write short decision records (ADRs) on application-supplied row fetching and the sort order?**

> Work in the way you recommend. I do not need mockups or a visual companion, the reference design is enough.

*Result: the agent's suggestion was right.*


## 5. After 5 minutes

The human typed the next command: `/mattpocock-skills:to-spec`

## 6. After 6 minutes

**I plan to test the data table at two points: (1) the query logic (rows plus search, filters, sort and page go in, one page and a total come out), with unit tests whose cases are also sent to the demo server so both give the same rows; (2) the running demo in a real browser, with tests for plain HTML, React and Blazor. Does that match what you expect?**
- Yes, these two (Recommended)
- Add C# unit tests

> Yes. Unit tests for sorting, filtering and paging, and at least one test each that the React version and the Blazor version work with the component.

*Result: the agent's suggestion was right.*


## 7. After 8 minutes

****Sorting:** one column at a time.**

> You suggest: "**Sorting:** one column at a time." Please change that. By several columns. Holding Shift while clicking a heading adds that column to the sort order. The headings show which column comes first.

*Result: corrected, because it went against the task.*


## 8. After 9 minutes

The human typed the next command: `/mattpocock-skills:to-tickets`

## 9. After 10 minutes

**Approve the proposed split into 12 tickets (size, blocking links, merges or splits) and publish them as they are?**

> Looks good to me. Go ahead.

*Result: approved.*


## 10. After 12 minutes

The human typed the next command: `/mattpocock-skills:implement-spec The newest spec in the issue tracker.`
