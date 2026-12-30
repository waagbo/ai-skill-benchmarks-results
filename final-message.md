All 14 tasks are built and committed on `main`. Nothing has been pushed. Start it with `dotnet run --project src/TaskBoard.AppHost` and open http://localhost:5080.

**Verification**
- The build has no warnings, the format check is clean and all 83 tests pass (31 unit, 52 integration against PostgreSQL).
- A fresh clone with an empty home directory and package cache started with that one command. A Playwright walk through every `data-testid` in `TASK.md` passed, including drag and drop.
- After a restart the changes were still there and nothing was seeded again.
- The board and card dialog closely match the reference screenshots at 1440 px.

**Commits:** 16 in total: the spec and plan, one for each of tasks 1–13, one with review fixes, and one with the README.

**Fixed after an independent review** (seven findings; my tests had missed them). The two that could have changed your data:
- Saving a card from a board that loaded while someone else was moving it could undo their move.
- Changing only a card's list could put it above cards added in the meantime, not at the bottom.

**Check these**
- **Your automated check:** Playwright's `getByRole('option')` doesn't find the entries in Fluent's dropdown, so it can't pick a list in the card dialog that way. Clicking `[data-testid=card-dialog-list] fluent-option` by its text works.
- **Component rule:** the one plain link left is "Reload" in Blazor's fatal-error bar, which has to work when the app itself has crashed. The due date uses `FluentDatePicker` with the browser's native date input, as in the reference.
- **My layout choice:** "Delete board" is an icon-only button, because with text the filter box wrapped onto a second line.
- **Extra package pin:** `YamlDotNet` 18.1.2, because the version Aspire pulls in has a high-severity advisory and failed the build.

**Limits**
- I only tested in desktop Chrome, not Firefox, Safari or touch screens.
- The UI has no automated tests. I checked it with throwaway browser scripts that aren't in the repository.
- Sign-in has no lockout or rate limit; the spec doesn't ask for one.
- If the AppHost's user secrets are deleted but the database volume remains, the app won't start. The README explains the fix.

I removed the two database volumes my test runs created, so your first start seeds clean data.

---

## Review: Task board V1 at `223c0d7`

**Verdict: request changes.** The changes are small. I found no critical issues, but there is one user-visible bug and two important protections that no test covers.

Nothing was staged, so I reviewed the committed V1 against `SPEC.md`, with extra attention on the latest fix commit (`e5cddaf`).

**Checks, run on a temporary copy of that commit:**
- Build with `-warnaserror` and the format check are clean.
- All 31 unit and 52 integration tests pass.
- NuGet reports no vulnerable packages.
- I didn't run the app in a browser, so findings about UI behaviour come from reading the code.

### Critical
None.

### Required

**1. No test protects board isolation for existing cards** (`src/TaskBoard.Web/Features/Cards/CardPlacement.cs:12`)
I removed `&& c.List.BoardId == boardId` and every test still passed. Without that clause, a member of any board who knows a card ID could save, move or archive another board's card, or pull it onto their own board. The code is correct today, but a refactor could break it unnoticed.
*Fix:* add an integration test where a user calls save, move, archive and restore through their own board's URL with another board's card ID. Expect 404 and an unchanged card.

**2. No test protects the per-board write lock** (`src/TaskBoard.Web/Features/Boards/BoardAccess.cs:27-28`)
Disabling `FOR UPDATE` also left the suite green. `Card.Version` isn't an EF concurrency token, so this lock is what stops two simultaneous saves from both passing the version check (success criterion 10). The existing conflict tests send requests one after another.
*Fix:* add a test that runs two saves of the same card concurrently, pausing the first with an interceptor as `ConsistentReadTests` does. Expect one 204 and one 409.

**3. Double-clicking Restore can report a change by someone else** (`src/TaskBoard.Client/Components/ArchivedCards.razor:102-121`)
`RestoreAsync` has no busy guard. A second request sent before the first finishes gets 409, so the user sees "Someone else changed this card." `CardDialog.OnceAsync` exists to prevent exactly this.
*Fix:* apply the same `_busy` guard here. `BoardPage.DropAsync` (lines 140-155) can hit the same problem if a card is dragged twice before the board reloads.

### Optional

- **Malformed input returns 500.** I confirmed two cases on card save:
  - `"checklist":[null]` fails at `CardContents.cs:50`. Refuse null items with a 400.
  - A `\u0000` in the title also returns 500, probably because PostgreSQL rejects it. Refuse it in `Text.TryClean`.
- **Moving a card "before itself" sends it to the bottom** (`CardPlacement.cs:28-29`). The request returns 204 and the order `a,b` becomes `b,a`. The UI blocks this, so only direct API calls reach it. Return early when `beforeCardId == card.Id`.
- **A stale drop target also goes to the bottom silently** (same lines). If someone else has moved the target card away, the dragged card lands at the end of the list. Returning 409 would be clearer.
- **Sign-in has no lockout** (`AuthEndpoints.cs:22`). After 20 wrong passwords, the right one still worked. The README lists this as a known limit, which is reasonable for local use. Before exposing the app to a network, use `PasswordSignInAsync(..., lockoutOnFailure: true)`.
- **Two more checks have no test.** The suite stays green if you allow saving an archived card (`CardEndpoints.cs:26`) or restoring a card that isn't archived (`ArchiveEndpoints.cs:55`).
- **Reload after someone else archives the card just closes the dialog** (`CardDialog.razor:123-125`). The user gets no explanation. A short "This card was archived" message would help.
- **Some things can grow without limit.** This covers checklist items per save (`CardContents.cs:48`) and the archive list (`ArchiveEndpoints.cs:20-25`). Cap the first and paginate the second if boards get large.
- **Some queries load more than needed.**
  - `BoardEndpoints.cs:75-83` loads every card twice.
  - `ListEndpoints.cs:63` loads all of a list's cards, archived ones included, to answer a yes/no question.

  Neither is an N+1 problem.

### Nit
- `ArchivedCards.razor:52`: `Task.FromResult(View(item))` makes `View` return a dummy `bool`. A small named method would read better.
- `CardDialog.razor:121-122`: `Task.Yield()` relies on render timing. Having `Refresh` return the new `BoardDto` would remove that dependency.
- Add member, Create label and Delete board also lack busy guards, so a double-click can show a spurious error.

### What's done well
- Board routes share one membership filter, which gives the same 404 for "missing" and "not yours".
- Board reads use a consistent snapshot, with a test that forces a write in the middle.
- Server endpoints are small and grouped by feature, and request and response records keep entities on the server.
- Tests run against real PostgreSQL. They caught the mutations to the label and assignee checks, duplicate label names, stale archives and removed boards.

I'd do items 1–3 first, then the two 500s. Your checkout is unchanged.
