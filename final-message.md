Everything in `FOLLOW-UP.md` is built: comments, viewers, live updates and the upgrade of existing databases. It's on branch `comments-viewers-live-updates`, not pushed. The spec, its 8 tickets and task-board ticket 14 (which they depended on) are marked resolved. All tests pass (112 rules, 224 API).

- The branch starts from `task-board`, not `main`.
- Its first commit holds the spec, tickets and `GLOSSARY.md`/ADR edits that were uncommitted in your working tree.

**Checked**
- A clean start, and an upgrade from the previous version: data was kept, members became editors and Dave was added.
- Two-user walkthroughs in Chrome, and shorter ones in Edge and Firefox. These came before the code review fixes; some of the smaller fixes were only checked by building.
- The repo has no browser tests, as the spec says, so nothing automated guards behaviour like hidden controls or kept text.

**Code review:** it found no access-control hole. It did find that failed or slow requests could leave buttons disabled or lose an unsent comment. Those and the standards findings are fixed. One fix adds each card's list ID to the archived cards response, which goes beyond the spec's API contract.

**Known limits**
- Some actions tried while the server is down show the app's unhandled-error bar (commenting doesn't).
- In a simulated silent network drop, recovery took 64 seconds.
- Signing out in another tab loses typed text at the next change.
- At 1024×800, the comment field is below the fold in the card dialog.
- Filter text isn't shown back when you lose access, because I didn't count it as unsaved text.
- Real network hardware and screen readers weren't tried.

**Fluent UI components not used** (ticket 08 asks for this list)

| Where | Not used | Reason |
| --- | --- | --- |
| Errors, notices and the typed-text panel | `FluentMessageBar`, `FluentValidationMessage`, `FluentField` messages | Short text beside its control; the design has no bar with an icon |
| Due date | `FluentCalendar` | The browser's date field allows typing and has its own calendar |
| Headers | `FluentLayout`, `FluentAppBar` | Plain headers match the screenshots |
| Page, dialog and board layout | `FluentStack`, `FluentGrid`, `FluentSpacer`, `FluentDivider` | Scoped CSS gives the screenshots' spacing and the 1024-pixel layout |
| Headings and text | `FluentText`, `FluentLabel` | Real heading and paragraph elements |
| Lists and cards | `FluentCard` | A card is one button; a list is a drop zone |
| Counts, progress and due date | `FluentBadge`, `FluentCounterBadge` | The design shows plain text |
| Hover hints | `FluentTooltip` | The `title` attribute is enough |
| "Add a label", "Assign a member" | `FluentPopover`, `FluentAutocomplete`, `FluentCombobox` | Checkboxes in place keep tab order and Escape simple |
| Comments, members, archived cards, checklist | `FluentDataGrid` | Short lists, not tables |
| Dragging | `FluentSortableList` | Drop zones handle moves between lists |
| Loading text and error bar in `index.html` | `FluentSpinner`, `FluentLink`, `FluentErrorBoundary` | Shown when components may not render |

To try it, run `dotnet run --project src/TaskBoard.AppHost`. Sign in as `dave@example.test`, with the same password as the other seeded users, to see what a viewer sees. All agent worktrees are removed; the `cvl/*` ticket branches are kept.
