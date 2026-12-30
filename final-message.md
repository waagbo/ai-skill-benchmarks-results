All five changes are in, and `dotnet run --project src/TaskBoard.AppHost` still starts everything. The tests are now **71 unit tests** for the rules and **32 integration tests** against a real PostgreSQL, all passing. There are no browser tests in the repository.

**Where the new things are**
A **⋯** button next to *Members* opens *Labels*, *Archived cards* and, for the owner, *Delete board*. It's the one addition to the header in your reference design. You can also edit labels from *Add a label* in a card. Adding members and filtering already worked as you described.

**How I interpreted your answers**
- **Deleted boards** disappear for everyone, but their data stays in the database. There is no screen to bring one back.
- **"Nothing is deleted"** covers cards and boards. A checklist item, label or assignee you take off a card is still gone, as are a removed member's assignments.
- **Archived cards** are listed with title, list, date and labels. To read the rest, you restore the card.
- **No overwriting** covers card edits, moves (including reordering within a list) and removal. If two people rename the same list or label, the last one wins.
- **"Not needed now"** I took to mean live updates, so there are none.

**Checks**
- Data created with the previous version survives the upgrade.
- I checked the screens in Chrome with temporary scripts, including the earlier flows that use your `data-testid`s.
- A second review found that *Remove card* could archive a card someone had just moved, and that reordering within a list could be silently undone. Both are fixed and covered by tests.

As before, I've only tested in Chrome, and dragging on a touch screen is untested. Nothing is committed. The [README](README.md) is updated to match.
