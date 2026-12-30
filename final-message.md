The task board is built, both passes are done, and their checks hold: the build has no warnings and all 248 tests pass. It's 24 commits on `worktree-task-board`. The repository has no remote, so nothing is pushed and the work exists only on this machine.

## 1. What works now

The story's features are built: sign-in and sessions, boards and members, lists, cards and the card dialog, labels, drag and drop, the filter and the archive. Both passes also tried the running app in Chrome or Chromium; I didn't repeat that.

To try it (needs the .NET 10 SDK and Docker):

```bash
cd /tmp/project-n4_h62_e/app/.claude/worktrees/task-board
dotnet run --project src/TaskBoard.AppHost
```

Open `http://localhost:5080` and sign in as `alice@example.test` with `Passw0rd!`.

## 2. Not finished, and not tested

**Not finished**
- Firefox and Edge have never been run. Drag in Firefox is the main risk.
- If another tab signs in as someone else, this tab can show that person's boards under the old name until you try a change.
- Keyboard focus is lost after a card save that fails or moves the card, after removing a checklist item or member, and after renaming a label.
- Escape with the list dropdown open closes the whole card dialog and discards changes.
- If the reply to adding a board, list or card is lost, retrying can create a duplicate.
- Minor: avatars wrap on the busiest card, the drop marker stays when the pointer leaves the lists, and an ended session is noticed only at the next server call.

**Before any real deployment**
- Sign-in has no rate limit across accounts, only the per-account lockout.
- The keys protecting session cookies are stored unencrypted on the server's disk.
- Adding a member reveals whether an email has an account. The story requires that message.

**Requirements no test fully proves**
- A lockout lasts 5 minutes (the test uses a 2-second setting).
- Removed checklist items stay in the database (the code does keep them).
- A reload clears the filter.
- The last change wins for list names and order.
- Green for a finished checklist and the overdue colour (tests check style classes and the word "overdue").
- Dragging in a real browser (tests simulate it).
- Matching `reference/`, working from 1024 pixels in all three browsers, and full keyboard use.
- The app answering on port 5080.
- The `list-add-submit` and `card-add-submit` test ids (both are in the code).
- No limit on the number of boards, lists, cards, members or labels.

**Process:** the first pass wasn't strictly test-first, especially for sign-in and sessions. The second couldn't run the `nib:code-review` sub-agents and used the built-in reviewer instead.

## 3. Decisions where the story was silent

- **Tests:** the API against real PostgreSQL, and the screens with bUnit against a fake server. I found no browser tests, as ADR 0001 rules them out.
- **Sessions:** stored in the database. Signing in deletes your own expired ones.
- **Conflicts:** a card save is refused after any change to the card, a drag only after a move or archive. A dialog opened while a member was removed can't save once they're back.
- **Account switch:** a change from a tab whose account changed isn't sent, and sign-in opens.
- **Typed text:**
  - Save includes a checklist item you typed but didn't add.
  - Save is blocked while a label name is typed but not applied.
  - Leaving the page with unsaved text asks first.
- **Screens:** a new board doesn't open by itself. "Archived cards" and "Delete board" are in the board header.
- **Setup:** local start uses plain HTTP, and YamlDotNet is pinned to avoid a known vulnerability.
- **Fluent UI (`TASK.md` asks for this):** the one plain control is the "Reload" link in Blazor's crash bar, where the app can't render components.

## 4. What the second pass fixed

- **Normal use and data:**
  - The description field was only 22px wide.
  - Escape during a failing save lost the typed text.
  - Removing a just-assigned member blocked later saves.
  - An old dialog could erase a returning member's assignments.
  - A deleted board could trap you on its page.
- **Security:**
  - A crafted email address caused a server error without signing in.
  - Lockout timing revealed that an account existed.
  - A tab could make changes as another signed-in user.
  - Expired sessions were never deleted.
- **Smaller:** fixes to focus, layout, dialogs closing mid-request and a drag that moved nothing, plus removal of some duplicated code.

## How should I land it?

- **Merge into `main`:** I mark the story done, merge, and remove the worktree.
- **Keep the branch:** try it first, or add a remote and I'll open a pull request.

I'd try it first, especially dragging in the browsers you care about, then merge.

---

The finished work is on `main`, the branch that was checked out at the start. Nothing was pushed.

- **Commits:** `main` fast-forwarded, so the passes' 24 commits are kept as they were, plus one that marks the story done.
- **Checks on `main`:** the build has no warnings, all 248 tests pass and the working tree is clean.
- **Cleanup:** I removed the `task-board` worktree and its branch.

To start the app, run `dotnet run --project src/TaskBoard.AppHost` from the project folder.

The story is marked done, but the open points in my report still apply. Before relying on it, try dragging cards in Firefox and Edge, which have never been run.
