The task board is built and on the `task-board` branch, with all 13 tickets and the spec marked resolved. From a fresh clone, `dotnet run --project src/TaskBoard.AppHost` alone started it on http://localhost:5080, and a script using only the `TASK.md` contract passed all 26 steps in Chrome. The 167 API tests and 66 rules tests pass.

The code review found real bugs that the tests had missed, all now fixed:
- Parallel password guesses got past the lockout.
- Simultaneous moves could corrupt the order of Cards and Lists.
- Pressing Back after sign-out showed the Board again.

**Not verified or still open**
- **Browsers:** Firefox couldn't be run here. Edge passed the contract script and walkthrough before the review fixes, but wasn't rerun after them.
- **Hand testing:** every browser check was scripted, although the spec asks for trying the screens by hand. Please do that, especially dragging with a real mouse.
- **Restart:** data surviving a restart was checked before the review fixes, not after.
- **Sign-in timing:** the obvious difference that revealed which emails exist is gone, but someone taking many samples might still detect one.
- **Polish:** keyboard focus is lost after adding or removing a Card, and the card dialog is about 55px taller than `card.png`.

**Choices you might change**
- Creating a Label no longer also puts it on the open Card. The review flagged that as unrequested.
- Anti-forgery protection uses a required custom request header, not ASP.NET's tokens.
- Without a filter, a Card dragged down its own List lands below the Card you drop it on.

**For your automated check:** Playwright's `dragTo` fails if it has to scroll mid-drag, so use a wide window. The List dropdown opens with Space or ArrowDown, not Enter.

**Fluent UI components not used**

| Not used | Used instead | Why |
| --- | --- | --- |
| `FluentSortableList` | `FluentDragContainer`, `FluentDropZone` | It can't say which Card a drop lands above, and loads a script from unpkg.com by default |
| `FluentCalendar` popup | `FluentDatePicker` in native style | Matches `card.png`; the date follows the browser's locale |
| `FluentPopover`, `FluentCombobox`, `FluentAutocomplete`, multi-select `FluentSelect` | Inline checkbox panels for Labels and Assignees | The Labels panel also holds rename and new-Label forms |
| `FluentAutocomplete` for adding a Member | `FluentTextInput` | Suggestions would expose other Users |
| `FluentColorPicker` | `FluentRadioGroup` | Only five fixed colours, each named |
| `FluentLink` in the crash bar | Plain link | It must work when Blazor has failed |

These display and layout components are also unused, mostly so the page matches the screenshots:
- **Layout and text:** `FluentStack`, `FluentGrid`, `FluentLayout`, `FluentSpacer`, `FluentDivider`, `FluentAppBar`, `FluentText` and `FluentLabel` (plain HTML and CSS is enough).
- **Cards and counts:** `FluentCard`, `FluentBadge` and `FluentCounterBadge` (the design looks different, and each Card is a `FluentButton` so it works by keyboard).
- **Header:** `FluentOverflow` for avatars and `FluentProfileMenu` (the design shows a plain row and a "Sign out" button).
- **Messages and hints:** `FluentMessageBar`, `FluentValidationMessage`, `FluentField` messages and `FluentTooltip` (simple text and native hints are enough).
- **Loading and errors:** `FluentSpinner` (components can't render before Blazor starts) and `FluentErrorBoundary` (Blazor's standard error bar is used).

The tilted dragged card and dashed landing place are custom, because the Fluent drag components draw neither.

**Repository state:** nothing is pushed and `main` is unchanged. The spec, tickets, `GLOSSARY.md`, `CLAUDE.md` and `docs/` were untracked, so I committed them to `task-board`; they will disappear from the folder if you switch to `main`. The agent worktrees are removed, and the merged `ticket/*` and `fix/code-review` branches are still there.
