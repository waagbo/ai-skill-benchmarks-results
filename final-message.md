The task board is built. `dotnet run --project src/TaskBoard.AppHost` starts it on `http://localhost:5080`, and all 11 features are in. The board and card dialog match your screenshots closely. A clean copy with an empty NuGet cache was up in about a minute with no warnings; the PostgreSQL image was already downloaded.

**How I checked it**
- 40 API and browser tests pass, three runs in a row, including the `data-testid` contract.
- A second agent reviewed the code and found two serious defects my tests had missed: a crafted sign-in link could send you to another site, and after pressing Enter, the next entry was appended to the previous one. Those and its smaller findings are fixed, most with a new test.
- I only tested in Chrome on Linux. Touch dragging was emulated, not tried on a real device.

**Where I deviated from the Fluent UI rule**
- **Drag and drop** is my own script. `FluentSortableList` downloads a library from unpkg.com at run time and sets no touch hold delay, so swiping on a card would likely drag it instead of scrolling. `FluentDragContainer` only reports which item was dropped on which, too little for the tilted card and dashed gap in your screenshot.
- **The "Reload" link** in the crash bar is plain HTML, because it has to work when Blazor has stopped.

**For your automated check:** the list field in the card dialog is a Fluent dropdown, not a native `<select>`, so a script has to click it and then the list name. Playwright's `getByRole` also misses most Fluent buttons and options.

**Decisions I made that you might change**
- *Remove card* deletes at once, without asking.
- Only the owner adds or removes members, using the email of an existing user. There is no sign-up.
- A card with a past due date shows as overdue even in *Done*.
- Lists are reordered from their `…` menu, not by dragging.
- Without a mouse, cards move with `Alt` + arrow keys.
- A new board has no lists and starts with the same five labels.
- Ten wrong passwords lock an account for five minutes.

**Not in this version:** the board doesn't update live when someone else changes it, and boards, lists and labels can't be deleted.

Nothing is committed yet. `README.md` explains how to run the tests.
