The task board is built on branch `worktree-task-board`, and both passes are done. I checked the result: everything is committed, the build has no warnings or errors, and all 164 tests pass. There is no remote, so nothing is pushed and **the work exists only on this machine**.

## 1. What works now

The story's features are built: sign-in, boards and members, lists, cards and the card dialog, drag and drop, archive and restore, labels, due dates, filter and seed data. The exceptions are in section 2.

To try it, with Docker running, from the repository root:

```
cd .claude/worktrees/task-board
dotnet run --project src/TaskBoard.AppHost
```

Open `http://localhost:5080` and sign in as `alice@example.test` with `Passw0rd!`.

I started it this way: Alice could sign in, the board was seeded and a removed card left the board. I didn't look at it in a browser, but both passes did, in Chrome. I removed the data volume my run created, so your first start seeds a fresh database.

## 2. Not finished, and requirements without a test

**Not finished or not verified**
- Firefox and Edge are untested, though the story names them.
- Keyboard focus still disappears after clearing a due date, removing a checklist item or member, "Restore", "Remove card", or saving a card into another list. The story asks for visible focus, so this falls short.
- If the server's reply is lost, retrying an add can create two, and retrying a card save says someone else changed it. A drag can say the card was not moved when it was.
- Text in an open card or rename form is lost if someone else removes that list and your board reloads.
- On Windows or macOS, the first start may ask you to trust a development certificate. That would break the "no other step" rule in `TASK.md`. Linux didn't ask.
- There is no rate limit, so anyone who knows an email address can keep that account locked.
- The keys protecting sign-in cookies are stored unencrypted in your user profile. Change that before any deployment.
- A board owner can learn whether an email address has an account, because the story requires that message.
- The second pass had no independent review of its own changes.

**No test proves these**
- "Task board" in the top bar opens the overview.
- The board header shows members' initials.
- Escape discards edits, and clicking outside the card dialog does nothing.
- Archived cards are left off the board, its counts and the filter.
- A removed list stays in the database.
- Two drags at the same moment can't both succeed (only simultaneous saves are tested).
- Changes survive a restart, and the database keeps its password. Only the data volume setting is tested.
- The server's refusal of a save or drag makes "Reload" appear. Server and screens are only tested separately.
- The filter is not saved.
- `card-dialog-list` from the verification contract is in the page, but no test looks for it.
- Appearance, the 1024-pixel width, the drag placeholder, visible focus and real-browser dragging are checked only by hand (`docs/testing.md`).

## 3. Decisions where the story was silent

- Sessions are stored in the database, so a copied cookie stops working after sign-out.
- Reordering cards within a list doesn't block someone else's "Save".
- A failed drag also drops later queued drags of that card.
- If the card you drop onto has left the list, yours goes to the bottom.
- An assignee who has since been removed from the board is left out of a save without a message.
- A new board appears on the overview but doesn't open.
- Dates are always day first.
- The drag library (Sortable.js) is kept in the repository instead of loaded from a public server.
- `YamlDotNet` is pinned to 18.1.2, because Aspire brings in a version with a serious security advisory.

**Where Fluent UI isn't used** (the story asks me to name these)

| What | Why |
| --- | --- |
| Sign-in, add and rename forms are plain `<form>` | The library has no form component |
| Board and card tiles are a clickable `div` around `FluentCard` | To open with click and Enter |
| Headings, lists and layout are plain HTML and CSS | Keeps their meaning and matches the screenshots |
| Icons are our own drawings in `FluentIcon` | Avoids downloading the icon package |
| Loading and crash messages are plain HTML | They must work when Blazor isn't running |
| The "Rename" hint on checklist items is the browser's tooltip | No reason was given, and `FluentTooltip` exists |

## 4. What the second pass fixed

- Two failed drags in a row could leave a card where it was dropped.
- Reloading the board during a save undid a drag on screen.
- Picking an assignee who was then removed from the board blocked every later save from that dialog.
- The server accepted a drag naming another board's card.
- Text typed during "Reload" was overwritten.
- A new label's colour could be changed while saving.
- A failed board delete didn't reload the board.
- Keyboard focus vanished after add and rename forms, list moves, and "Close" or "Cancel" in dialogs.
- An overdue card with two people wrapped onto a second row, and the card dialog's spacing didn't match the reference.
- Reloading the page during a database outage showed raw JSON instead of a way to retry.

**How should I land the branch?** A pull request isn't possible without a remote, so the choices are:
- **Merge into `main`:** I mark the story done, merge and remove the worktree.
- **Keep the branch:** nothing changes until you decide.

I'd try it in your browser first, then merge.

---

The finished work is on `main`, committed locally, and nothing is pushed. On `main`, the build has no warnings or errors, all 164 tests pass and the working tree is clean.

- **Commits:** there are 22 new ones. I split the first pass's single large commit into four: shared code, client, server and AppHost. Each of the four builds cleanly and passes the tests it has. The later commits keep their messages and order.
- **Story:** it is marked `done`, with the main open points noted under `## Comments` in `journal/task-board/story.md`. Two matter most: keyboard focus still disappears after some actions, and Firefox and Edge are untested. If either should hold the story open, set its status back.
- **Cleanup:** I removed the `task-board` worktree and its branch.

To run it, with Docker running, from the repository root:

```
dotnet run --project src/TaskBoard.AppHost
```

Then open `http://localhost:5080` and sign in as `alice@example.test` with `Passw0rd!`.
