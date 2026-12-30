All 14 tickets are built and merged on the branch `task-board` (tip `a591e64`), and each is marked `resolved` in `.scratch`. The last run had 192 tests passing (67 domain rules, 125 API). The branch isn't merged into `main`, and nothing was pushed.

To try it, with Docker running:

```
git checkout task-board
dotnet run --project src/TaskBoard.AppHost
```

Then open `http://localhost:5080` and sign in as `alice@example.test` with `Passw0rd!`.

**Code review**
- **Fixed:** `card-dialog` didn't contain the Save and Remove buttons, which your automated check could have failed on.
- **Fixed:** a card could become impossible to save after a Member was removed.
- **Fixed:** the conflict checks now live in the shared domain code, as the spec requires, and the extra seed description is gone.
- **Fixed:** removing a Member could fail with a server error if a card Save unassigned them at the same moment.
- **Cleanup:** I had the two style-rule breaches and the most worthwhile duplication fixed.
- **Left as is:** the smaller code-smell suggestions, such as repeated validation and error-response code.

**Deviations from `TASK.md`**
- **Keyboard moves:** a card can move to another list without a mouse, but can't be reordered within its list. You accepted this in the spec.
- **Drag and drop:** it uses `FluentDragContainer`/`FluentDropZone`, not `FluentSortableList`, which loads a script from unpkg.com and crashed the app when that was blocked.
- **Native HTML:** forms are native `<form>` elements around Fluent controls, and the "Reload" link on the crash bar is a plain link.
- **Date field:** it uses the browser's native date input to match the screenshot, so the date format follows the browser.
- **Additions not in the screenshots:** an "Archived cards" button, a board "⋯" menu, and ✕ buttons on checklist items and assignees.
- **Overdue cards:** their footer uses some of the right padding, and the date badge text is smaller.

**Choices the spec didn't cover, worth a check**
- **Limits:** sign-in locks for 1 minute after 5 failures. Names and text fields have length limits.
- **Members:** any Member can view the Members list, and removing a Member asks for no confirmation.

**Not verified**
- **In a browser:** adding or renaming labels, renaming or removing checklist items, unassigning, clearing a due date, restoring to a chosen list, a refused drag, the sign-in lockout and most error messages.
- **Devices and browsers:** only Chromium was used, at desktop width. Touch dragging was only emulated, and screen readers weren't tried. Below about 1300px I'd expect the board header to wrap.
- **Fresh machine:** it started with an empty home folder, but the .NET SDK and Postgres image were already installed.

I removed all the worktrees. The `ticket-01` to `ticket-14` branches are still there and fully merged, so you can delete them. A few unnamed Docker volumes remain; I couldn't tell whether they came from this work, so I didn't touch them.

---

The finished work is now on `main`, the branch that was checked out at the start. The working tree is clean, and nothing was pushed.

- **App code:** `main` was fast-forwarded to `task-board`, so the existing ticket, merge and fix commits are kept as they were.
- **`3502839`:** adds `GLOSSARY.md`, `CLAUDE.md` and `docs/agents/`.
- **`adafa83`:** adds the spec and the tickets, marked resolved.

I didn't re-run the tests, since these steps changed no code after `a591e64`. You no longer need `git checkout task-board` before running the app. `task-board` and the `ticket-*` branches are still there if you want to delete them.
