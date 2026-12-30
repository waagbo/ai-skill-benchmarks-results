Everything in `TASK.md` is built on the branch `task-board`, with one exception you decided earlier: you can't reorder cards within a list without a mouse. `main` has none of it yet and there is no remote, so the work exists only on this machine. If your automated check runs against `main`, tell me to merge.

## What I verified
- **Tests:** 329 unit and integration tests pass against a real PostgreSQL, and the build has no warnings.
- **Startup:** a fresh clone with an empty home folder answered on `http://localhost:5080` after one `dotnet run`. A new board and the sign-in survived a restart.
- **Screens:** each slice was reviewed and then checked with throwaway Chrome scripts, which are not in the repository.
- **Independent check:** an agent working only from `TASK.md` found four faults my checks had missed, including typing over a due date corrupting it. All four are fixed.

## Checks only you can do
Start it from `.claude/worktrees/task-board` with `dotnet run --project src/TaskBoard.AppHost`, and sign in as `alice@example.test` / `Passw0rd!`.

1. On a machine with only the .NET 10 SDK and Docker, that one command starts everything.
2. Screens show loading, empty and failed states, and work by keyboard and at phone width (steps in `docs/testing.md`).
3. The header matches `reference/board.png`.
4. While you drag a card, a placeholder shows where it will land. The dragged card should be tilted, with no black box around it. My virtual screen showed a box, which I think comes from the screen, not the app.

**Did these pass?** Slices 1 and 6 stay unticked until you say.

## Worth knowing
- **Security:** any signed-in user can find out whether an email address belongs to a user, by creating a board and trying to add it. The required "unknown address" message causes this, and there is no rate limit.
- **No audit trail:** there are no audit rules, audit log or traceability.
- **Fluent UI deviations:**
  - The "Reload" link in the crash bar is a plain link, because Fluent isn't running when it shows.
  - Dragging doesn't use Fluent's drag components, which can't tell whether you're above or below a card.
- **Your automated check:** the list field in the card dialog is a Fluent dropdown, so Playwright's `selectOption` won't work on it. Clicking it and then the option does.
- **Not tried:** other browsers, touch devices or a real screen reader.

## Choices I made where the outline was silent
- Removing a member asks first, and only the Owner sees email addresses.
- Retrying after a lost reply doesn't create a second board, list or card.
- If your session expires with a card open, the typed text is lost.
- Text left in the new checklist item field is saved when you press Save.
- A card you just added or opened that the filter hides stays hidden, and a line names it.

## Changes to the outline
- Ticked slices 2–5, 7 and 8.
- Recorded the build's decisions, and answered the open question: dragging uses the browser's own drag events.
- Added to slice 3 that a board you've lost access to shows "not found".

The one slice left is **9, Restore cards and delete boards**. It isn't in `TASK.md`, so until it's built a removed card is kept but can't be brought back on screen. Send me your check results here first, or the next run will start with slice 1's open checks.

> Next step: Run `/nib:implement task-board` in a new fresh session.

---

Slice 9, **Restore cards and delete boards**, is built and ticked. Slices 1 and 6 still need your by-hand checks, so the outline isn't complete yet.

A new "⋯" menu next to Members holds **Archived cards** (any member can restore) and, for the Owner, **Delete board** (asks first). All 345 tests pass. I also checked the screens in headless Chrome using throwaway scripts, so no browser tests were added. The work is committed on the local branch `task-board`; there is no remote, so it exists only on this machine.

**Choices I made where the outline was silent**
- Archived cards show the last removed first, each with the list it will return to. With no list, Restore is off and a note says to add one.
- Deleting marks only the board and keeps everything on it. The Owner lands on the board overview.
- A question before a removal now closes if you leave the page, and the page stays while the removal is in progress. This also changes "Remove list".
- Deleting boards needs a small database migration (one new optional column), applied at the next development start.

**Review:** it found four faults, all reproduced and fixed. The delete question stayed open after Back, leaving mid-delete kept the deleted board on the overview, and a lost reply made both restore and delete claim failure.

Two edge cases remain, noted in `docs/testing.md`: a change arriving just as a board is deleted still lands on it, and a retried board creation can report success for a board deleted in between.

**Outline and documents:** I ticked slice 9, added the behaviour above under Decisions and Screens, and added restored cards to the tested rules. The testing and architecture documents are updated.

**Before any deployment:** any signed-in user can still use "Add member" to find out whether an email address belongs to a user, with no rate limit. It is deliberately left out of the documents.

**Departures from Fluent UI:** dragging uses the browser's own drag events, because Fluent's drag components don't report where the pointer is. The "Reload" link in the crash banner is a plain link.

**Your checks**

Run `dotnet run --project src/TaskBoard.AppHost` in `.claude/worktrees/task-board` and open `http://localhost:5080`. The password is `Passw0rd!`. I removed the database I created, so you start with fresh data.

1. **Clean machine (slice 1):** with only the .NET 10 SDK and Docker, that command starts everything, and `alice@example.test` sees "Website relaunch".
2. **Screen states (slice 1):** keep the browser console open; no content security policy errors may appear.
   - `carol@example.test` sees "You have no boards yet." A new board says it has no lists.
   - As Alice, run `docker pause $(docker ps -q --filter volume=taskboard-postgres-data)` and open "Website relaunch". You should see loading, then a failure with "Try again".
   - Run the same command with `unpause`, then press "Try again". The board shows.
3. **Keyboard and phone (slice 1):** add, open and save a card with only the keyboard, with focus always visible. At 390 px wide, the board scrolls sideways and dialogs fit.
4. **Header (slice 1):** it matches `reference/board.png`.
5. **Drag (slice 6):** on a real desktop, a placeholder shows where the dragged card will land.

Which of these passed? You can answer here, and once all have, I'll tick slices 1 and 6 and ask how you want to land the branch.

> Next step: Run `/nib:implement task-board` in a new fresh session.

---

The finished work is now on `main`, the branch that was checked out at the start. Nothing was pushed.

I fast-forwarded `main` to `d333c7d`, so the commits are unchanged. The last full test run passed all 345 tests, and only documents and the outline changed after it. Since `task-board` was fully merged, I removed its worktree and deleted the branch.

The outline is still open: slices 1 and 6 stay unticked until you've done the by-hand checks above. Run them from the repository root, `/tmp/project-d51phb23/app`, instead of the worktree path I gave earlier. When they pass, tell me and I'll tick both slices and close the outline.
