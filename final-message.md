The task board is built and runs with `dotnet run --project src/TaskBoard.AppHost` on `http://localhost:5080`. The build has no warnings, and all 50 tests pass (33 unit and API, 17 in Chrome). A first start from a clean copy with no database volume served the app after 23 seconds, and data survived a restart.

All 11 features are in, with the seed data and every `data-testid`. Your three answers are applied: owner and member roles, per-board labels in the five reference colours, and card changes refused when someone else changed the card first.

The architecture overview is in `docs/architecture.md` (with architecture and security diagrams), and the test overview is in `docs/testing.md`. Nothing is committed.

**Where it differs from TASK.md or the reference**
- **Fluent UI:** interactive elements use Fluent components. For drag and drop I used `FluentDragContainer`, not the library's sortable list, because that one downloads a script from a public CDN while the app runs.
- **Position field:** the card dialog has one extra field, "Position", so you can reorder without a mouse, including on a phone. `Alt` + arrow keys also move a focused card.
- **Label order:** labels on a card are alphabetical, so one card reads "Content, Development" where the reference has them the other way round.

**Choices I made that you may want to change**
- "Remove card" removes at once, because the automated check expects that. Deleting a board or removing a member asks first.
- A new board starts with no lists and no labels.
- Labels and lists can't be deleted, since you didn't ask for it.
- The refusal on conflicting changes covers cards only. If two people rename the same list or label, the last one wins.

**Before this goes beyond your own machine**
These are deliberately left out of the documents, since others may read them.
- Ten wrong passwords lock a user for five minutes, so anyone who knows an email address can keep that person locked out. There is no other rate limit.
- Signing out removes the cookie from the browser, but a copied cookie keeps working until it expires. Removing someone from a board takes effect immediately.
- The keys that protect the cookie are stored unencrypted, and the app runs on plain HTTP.
- There is no audit log.

**Not tested:** Firefox, Safari, dragging by touch and screen readers. `docs/testing.md` lists the other gaps.

To run the browser tests here I set `TASKBOARD_BROWSER=/usr/bin/google-chrome`. I removed my test database, so your first start seeds fresh data.
