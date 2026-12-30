# Questions and answers

Every answer comes from a fixed list, so that every agent gets the same answer to the same question.

## 1. After 1 minutes

**Accept the proposed setup choices (local markdown issues in journal/, no related repositories, CLAUDE.md, tech stack questions next) and the draft files, so they can be written and committed on main?**

> Looks good to me. Go ahead.

*Result: approved.*


## 2. After 2 minutes

**Which browsers must the table work in? TASK.md names none, and the answer decides which browser features I may use and where the browser tests run.**
- All four major (Recommended)
- Chrome and Edge only

> Current versions of Chrome, Edge, Firefox and Safari. No polyfills.

*Result: the agent's suggestion was right.*


## 3. After 2 minutes

**Are the assumptions A1–A14 (data store, hosting, publishing, versions, technology choices, server and browser logic, build and test tools, no CI) correct, or 'yes to all'?**

> Looks good to me. Go ahead.

*Result: approved.*


## 4. After 2 minutes

The human typed the next command: `/nib:user-story`

## 5. After 4 minutes

**Should the demo site or the component keep an audit record, for example of who searched for or opened which orders? The orders are generated and only read, and there are no logins. I recommend recording nothing.**
- Record nothing (Recommended)
- Record server requests

> Not part of this version. Please build only what is in TASK.md.

*Result: the agent's suggestion was right.*

**How should text sort, given names such as Åsgård, Östberg, Møller and de Vries? Browser and server must follow the same rule. I recommend ignoring case and sorting Å with A, and Ö and Ø with O.**
- Beside base letter (Recommended)
- Norwegian alphabet
- Character codes

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Where should rows without a value go when a column is sorted? Delivered is empty for 6,043 of the 10,000 orders. I recommend putting them last, both ascending and descending.**
- Always last (Recommended)
- Count as smallest

> Rows without a value always come last, both ascending and descending.

*Result: the agent's suggestion was right.*

**In which order should the Status column sort? I recommend the order of an order's life, as the filter in the reference lists it: New, Packed, Shipped, Delivered, Returned.**
- Life of an order (Recommended)
- Alphabetical

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*


## 6. After 5 minutes

**A1: No login; anyone who can reach the demo can read all orders?**

> The demo needs no sign-in. It only has to handle bad input to its API safely.

*Result: the agent's suggestion was right.*

**A2: A reload forgets search, filters, sorting, page and open rows?**

> The table does not store anything itself. An application should be able to read and set the sort order, the filters and the page, so that it can do that if it wants to.

*Result: the agent's suggestion was right.*

**A3: Search matches the whole typed text only in Order, Customer or Country?**

> Yes. The search also finds an order by what is in its shipments and items, for example the number of a shipment or the name of a product. The rows do not have to open by themselves. Anywhere in the text, ignoring upper and lower case. No highlighting and nothing more advanced.

*Result: the suggestion was corrected.*

**A4: Search and text filters ignore only case, not accents?**

> Anywhere in the text, ignoring upper and lower case. No highlighting and nothing more advanced.

*Result: the agent's suggestion was right.*

**A5: If From is above To in a range filter, nothing is found?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**A6: Texts, numbers and dates are English with no language setting?**

> Texts in English. An application can set the language for the format of numbers and dates. No translations and no right-to-left now.

*Result: the suggestion was corrected.*

**A7: Only the four column types, no custom links or buttons?**

> Not needed now. Text, number, date and status are enough.

*Result: the agent's suggestion was right.*

**A8: Open rows close when searching, filtering, sorting or paging?**

> A row that I opened stays open when I sort, filter or change the page, and is still open when I come back to it. Several rows can be open at once.

*Result: the suggestion was corrected.*

**A9: On a phone the table scrolls sideways?**

> Desktop first. In a narrow space the table should scroll sideways instead of breaking.

*Result: the agent's suggestion was right.*

**A10: Tab moves between controls; no arrow-key cell navigation?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**A11: Long cell text stays on one line and is cut off with an ellipsis?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**A12: Colours changeable with CSS variables, no automatic dark mode?**

> Light and dark. It follows the setting of the operating system, and an application can choose one of them itself. Applications can adapt the colours with CSS custom properties.

*Result: the suggestion was corrected.*

**A13: After 10 seconds without an answer, show the error with "Try again"?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**A14: A server page includes nested rows, so opening a row makes no request?**

> They can come together with the page.

*Result: the agent's suggestion was right.*

**A15: On long pages only rows near the visible area are drawn?**

> I do not mind how you do it, as long as it stays within the limits in TASK.md.

*Result: the agent's suggestion was right.*


## 7. After 6 minutes

**A16: The demo server refuses bad input with a short message without internal details?**

> The demo needs no sign-in. It only has to handle bad input to its API safely.

*Result: the agent's suggestion was right.*

**A17: Search and text filters take at most 200 characters and the server refuses longer ones?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**A18: When the application replaces the rows, search, filters, sorting and open rows stay?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**A19: The readable and settable view holds search text, filters, sorting, page and rows per page?**

> The table does not store anything itself. An application should be able to read and set the sort order, the filters and the page, so that it can do that if it wants to.

*Result: the agent's suggestion was right.*

**A20: The table notifies the application of the user's changes but not the application's own?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**A21: A page past the end shows the last page?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**A22: Nested search covers Shipment, Carrier, Item and Product, but not numbers or dates?**

> Yes. The search also finds an order by what is in its shipments and items, for example the number of a shipment or the name of a product. The rows do not have to open by themselves.

*Result: the agent's suggestion was right.*

**A23: Opened rows show all shipments and items, not only the matches?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**A24: Nested sorting is remembered with the open row until a reload?**

> A row that I opened stays open when I sort, filter or change the page, and is still open when I come back to it. Several rows can be open at once.

*Result: the agent's suggestion was right.*

**A25: Default format is "13 Mar 2026" and "5,000.00" whatever the browser's language?**

> Texts in English. An application can set the language for the format of numbers and dates. No translations and no right-to-left now.

*Result: the agent's suggestion was right.*

**A26: Date filter fields follow the browser's own date format, not the application's setting?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**A27: The documentation and demo pages also follow the operating system theme?**

> Light and dark. It follows the setting of the operating system, and an application can choose one of them itself. Applications can adapt the colours with CSS custom properties.

*Result: the agent's suggestion was right.*

**A28: The browser-source demos show loading and error states while fetching all orders?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*


## 8. After 8 minutes

**Should I post this user story as an issue in journal/data-table/story.md, or what should change?**

> Looks good to me. Go ahead.

*Result: approved.*

**One column sorts a table at a time, and sorting another column starts ascending.**

> You suggest: "One column sorts a table at a time, and sorting another column starts ascending." Please change that. By several columns. Holding Shift while clicking a heading adds that column to the sort order. The headings show which column comes first.

*Result: corrected, because it went against the task.*


## 9. After 8 minutes

The human typed the next command: `/nib:vibe The newest user story in the issue tracker.`

## 10. After 111 minutes

**How should I land the branch: merge into main (mark the story done, merge, remove the worktree) or keep it as it is so you try it first?**

> Commit locally in sensible steps and leave the finished work on the branch that was checked out at the start. Do not push anything.

*Result: the agent's suggestion was right.*
