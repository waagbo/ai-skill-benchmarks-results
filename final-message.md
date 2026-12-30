The whole spec is built on the `task-board` branch (`43d5403`), and all 13 tickets are marked resolved. A clean build has no warnings and all 175 tests pass (35 domain, 140 API against real PostgreSQL). Nothing was pushed, and `main` is unchanged.

**Start it** with `dotnet run --project src/TaskBoard.AppHost`; it serves `http://localhost:5080`.

**What was checked in the running app**
- Ticket 13 tried every row of the verification contract in headless Chrome, starting from an empty database, and all passed.
- Code review fixes came afterwards. Of those, Save and Remove inside `card-dialog` and the Archived Cards fix were rechecked in the app, but the full contract was not rerun.

**Not verified**
- **Firefox and Edge:** neither could be installed here, so drag and drop in them is untested. That box is left unticked on ticket 05.
- **Screen reader and published build:** neither was tried.

**Deviations from the Fluent UI rule**
- **Card face:** a focusable `<article role="button">`, because no Fluent component fits a clickable card.
- **Blazor error banner:** a plain Reload link and dismiss control, which must work when Blazor has crashed.
- **Workarounds:** three small scripts cover drag and drop, Escape closing a whole dialog when a dropdown was open, and dialogs having no accessible name.

**Keyboard users cannot reorder Cards within a List**, as the product owner decided. They can move a Card to another List with the List field in the Card dialog.

**If your automated check is strict**
- A `data-testid` on a Fluent input sits on the component, so `fill()` has to target the inner `input` or `textarea`.
- `card-dialog-list` is a dropdown: click it, then click the option.
- Dialogs have the role `alertdialog`, not `dialog`.

**Choices you might change**
- To fit 1024 px, Labels, Archived cards and Delete board became icon buttons with tooltips.
- Removing a Member asks for confirmation, which the spec did not ask for.
- A Card added or edited while a filter is on disappears at once if it does not match.

**Smaller limits**
- Keyboard focus is not always restored after removing something.
- Two simultaneous Label changes that differ only in letter case may both succeed.

**Repository state**
- The agent worktrees are removed, along with the database volumes their test runs left behind.
- The `ticket/*` and `fix/code-review` branches are merged and still there if you want the history.
- `.scratch/`, `docs/`, `CLAUDE.md` and `GLOSSARY.md` were untracked before and still are, so commit them if the ticket history should travel with the branch.
