All 8 tickets are built on `comments-viewers-live-updates`, and the spec and tickets are marked resolved. On the final code, 373 tests pass (156 rules, 217 API), as reported by the last agent to change it. Nothing is pushed, since the repo has no remote, and the agents' worktrees are removed.

The branch starts from `task-board`. Its first commit holds the spec, tickets and glossary and ADR edits that were uncommitted there.

**Not verified**
- **Firefox:** it isn't installed, and the network policy blocks Playwright's download. Allowing `cdn.playwright.dev` would let it run.
- **Chrome and Edge 159:** both ran headless on Linux only.

**Code review**

I passed 13 items from the Standards and Spec reviews to one agent, which reports all of them fixed.

The biggest change came from a real fault: someone just removed or made a Viewer could still get a change through if it was already in progress. Every changing request on a Board now takes the Board lock in one place and checks the role again. This changes how all those requests are handled, and it was made after the review, so look at it before merging.

**Known gaps**
- A removed Member can, in a very narrow window, still be sent one more "changed" message. It holds only the Board's id, but the spec says they hear nothing after removal.
- Adding a Board, List, Card or Member, or renaming a List, still clears anything you type while that request is in progress.
- "Remove card" discards an unposted Comment without asking. The spec only covers Save.
- If a Save fails because the server is unreachable, Blazor still shows its unhandled-error message.

**Fluent UI components not used** (`TASK.md` asks for this list)

| Component | Reason |
| --- | --- |
| `MessageBar` | Errors and notices sit inline, beside what they're about |
| `Text`, `Label` | Plain semantic HTML |
| `Listbox`, `DataGrid` | The lists are neither selectable nor tabular |
| `Checkbox` | Viewers can't tick anything, so their checklists show icons |
| `Badge`, `CounterBadge` | Due dates and counts are plain icon and text |
| `Tooltip` | Native titles are enough |
| `Stack`, `Grid`, `Spacer`, `Card`, `Divider` | Layout is done in CSS |
| `Link`, `Spinner` in `index.html` | They show when Blazor isn't running |
