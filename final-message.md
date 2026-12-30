The task board is built and starts with `dotnet run --project src/TaskBoard.AppHost` on `http://localhost:5080`. All 11 features work, with your four decisions included.

**Checks I ran**
- 16 unit tests and 32 integration tests against real PostgreSQL pass.
- I drove the running app in Chrome with throwaway scripts, which are not in the repository, as you asked for no browser tests. This covered the `data-testid` contract, drag and keyboard moves, the dialogs, a database outage and phone width.
- A clean copy with an empty database started with the one command and seeded itself.

Browser testing and a separate review agent found bugs that I fixed. The worst: during a database outage, a save could report failure and still be applied later.

**Where I deviated from the Fluent UI rule**
- **Drag and drop:** I used `FluentDragContainer`, not `FluentSortableList`, because the sortable list downloads its script from unpkg.com while the app runs.
- **Plain HTML:** the "Task board" home link and the "Reload the page" link on the crash bar are ordinary links. A hidden button makes Escape work, because the Fluent dialog swallows the key.

**Choices I made that you may want to change**
- Without a mouse, Shift + arrow keys move the focused card. The list field in the card dialog also works.
- New boards start with the same five labels as the seeded one.
- A deleted board is hidden but kept in the database, with no screen to restore it.
- **Removing a checklist item deletes it for good** once you save. If "nothing is deleted permanently" covers items too, they need an archive of their own.
- A removed member's card assignments are hidden, and come back if you add them again.
- If two people edit the same card, the second save is refused rather than overwriting the first.

**Not covered**
- **Password guessing is not limited.** I recommend a lockout or rate limit before real use; TASK.md doesn't ask for one.
- There is no audit log, so you can't see who changed what.
- Other people's changes appear after your next action or a reload, not live.
- If the server's reply to "add" is lost, trying again can create a duplicate.
- Outside `Development` nothing is seeded, and without self-registration there is no way to create the first user.
- No CI runs the tests.

**Documents**
- `docs/architecture.md`, with architecture and security diagrams.
- `docs/testing.md`, with a diagram and the manual checks.
- `docs/user-stories.md`, linking each criterion to its test or manual check.

Nothing is committed; tell me if you want it on a branch.

---

I committed the work in five steps on `main`, the branch that was checked out at the start. Nothing is pushed, and the working tree is clean.

| Commit | What it holds |
| ------ | ------------- |
| `d2cc1de` | Board rules and messages, with unit tests |
| `3006da3` | Server API, sign-in, database and seed, with integration tests |
| `5981602` | Blazor browser app |
| `e60ebc1` | Aspire AppHost, which starts everything with one command |
| `ee5cc73` | Architecture, testing and user story documents |

I checked out each commit on its own and ran its tests. All passed: 16 unit tests in every commit, plus 32 integration tests from the second commit on.

The five steps are a tidy split of the finished work, not a record of the order I built it in. In the second commit the browser app is only a placeholder, so the app is first usable from the fourth.
