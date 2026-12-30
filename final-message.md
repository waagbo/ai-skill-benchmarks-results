All 21 tasks are done and all 11 success criteria pass. The work is on `feature/task-board-v1` in 26 commits; nothing is pushed.

Run `dotnet run --project src/TaskBoard.AppHost`, open `http://localhost:5080` and sign in as `alice@example.test` with `Passw0rd!`.

**Verification**
- On a fresh clone: no build warnings, 97 unit and 109 integration tests pass, and the format check passes.
- The fresh clone started with no packages or database, and its data survived a full restart. The Postgres image was already on this machine.
- Every `data-testid` in `TASK.md` was checked in the running app, and the screens match the references by eye.

**Security reviews**

Separate reviewer agents found real flaws in my code, including an open redirect after sign-in. I reproduced and fixed the confirmed ones. The second round of fixes is covered by tests but wasn't reviewed again, and I skipped the optional cross-model review.

**Departures from the plan**
- **Aspire:** version 17 deprecates the old AppHost setup, so I added `Aspire.Hosting.Dotnet`.
- **Security pin:** `YamlDotNet`, which Aspire brings in, had a high-severity advisory, so it's pinned to the fixed 18.1.2.
- **Tests:** I used xUnit v3 3.2.2, because version 4 breaks `dotnet test TaskBoard.slnx`.
- **Locking:** changes lock the whole board rather than one list.

**Fluent component rule:** one exception. The *Reload* link in the crash banner is plain HTML, because no component can render once the app has stopped.

**Please check by hand**
- **Dragged card:** drag one and see whether it's tilted with a blue outline. The style is applied when the drag starts, but my headless browser can't show the drag image.

**Limits I accepted**
- Locally, everyone shares one limit of 100 sign-ins a minute, because requests arrive through Aspire's proxy.
- If another tab signs in as someone else, an open tab keeps showing the old name. The server still checks access for the new user.
- If the card you're dropping onto has just been moved away, yours goes to the bottom of that list without a message.
- A board owner can find out whether an email has an account, because the spec asks for an "unknown email" message.
- Keyboard users reach the List field after the whole checklist when tabbing forward; Shift+Tab is shorter.

The criterion-by-criterion results are at the end of `tasks/plan.md`. I reset the local database, so your first run starts with clean seed data.

---

## Review of `feature/task-board-v1` (`main..4e6de37`)

**Verdict: request changes.** I found nothing Critical and two Required items, both small to fix. Nothing was staged, so I reviewed the whole branch. It builds with 0 warnings, all 97 unit and 109 integration tests pass, the format check passes, and the NuGet audit is clean.

### Required

**1. Loading the board can drop details from cards** (`src/TaskBoard.Web/Features/Boards/GetBoard.cs:15-25`)
`AsSplitQuery()` runs several separate queries with no shared snapshot, so a card moved between them corrupts the result.
- **Evidence:** with another user moving a card continuously, 167 of 1,500 reads were wrong; in the sample I captured, several cards had lost their labels.
- **Impact:** that is a worst-case load, but any change landing mid-read can do it. A label filter would then hide those cards until the next reload.
- **Fix:** open a `RepeatableRead` transaction before the query. With it, 0 of 1,500 reads were wrong. The patch has no regression test for this, because my stress test depends on timing.

**2. No test guards the separation between boards**
I could remove each of these `BoardId` conditions and every test still passed:

| Location | What breaks without it |
|---|---|
| `Cards/MoveCard.cs:24` | A card can be dragged to another board |
| `Cards/SaveCard.cs:63` | A card can be saved into another board's list |
| `Cards/SaveCard.cs:92` | A card can take another board's label |
| `Cards/SaveCard.cs:97` | Someone who isn't on the board can be assigned |
| `Members/RemoveMember.cs:43` | Removing a member unassigns them on every board |
| `Cards/ListArchivedCards.cs:20` | Archived cards from all boards are returned, including other people's |

The code is correct today. The tests never put one user on two boards, which is the case these conditions exist for.
**Fix:** `BoardIsolationTests.cs` in the patch. Its six cases pass now, and each fails when its condition is removed.

### Optional

3. **The character U+FFFE causes a 500** on sign-in (no account needed), label creation and adding a member. Name normalisation throws on it. Reject it in `Domain/TextRules.cs:9` and `Features/Auth/Login.cs:30` (in the patch).
4. **Two security behaviours are untested.** Tests stay green if PUT and DELETE skip the CSRF header (`CsrfProtection.cs:14`), or if using a session no longer keeps it alive (`DatabaseTicketStore.cs:69`). `GapTests.cs` in the patch covers both.
5. **Consider one helper for "find the board, lock it, check access again".** 14 endpoints call `LockBoardAsync` and repeat the checks by hand. An earlier access review already had to fix this pattern.
6. **`Services/ApiClient.cs:55` catches only `HttpRequestException`.** A timeout or an unreadable success response goes unhandled, and unsaved dialog edits would likely be lost.
7. **`SaveCard.cs` mixes validation with changes**, and the assignee and label merge blocks (lines 102-127) are nearly identical. Extracting them would shorten a long method.

### Nits
- `ListColumn.razor.cs:51`: `Cards[^1]` throws if the list is empty, which a failed move during a second drag could cause. Use `LastOrDefault()`.
- `ArchivedCardsDialog.razor:38`: **Restore** stays enabled during the request, so a double-click would likely report that someone else changed the card.
- `BoardPage.razor:26`: the empty `OnFilterChanged` handler looks dead but triggers the re-render. Add a comment.

### The five axes
- **Correctness:** apart from findings 1 and 3, I found no departures from the spec on the server or in the client code.
- **Readability and architecture:** clear names, small files and a clean server, client and contracts split. Findings 5 and 7 are the main improvements.
- **Security:** membership is checked in the queries, sessions are held on the server, and I saw no injection risk or secrets beyond the published seed password.
- **Performance:** no N+1 queries. A board with 1,000 cards loaded in 62 ms (median) at 675 KB, which is fine for small teams. The archived list has no paging and will keep growing.

### Not checked
I didn't run the UI in a browser, so the visual match, dragging, keyboard behaviour and the client findings rest on reading the code. I didn't repeat the fresh-clone or restart checks.

With the patch applied in a scratch clone, 97 unit and 118 integration tests pass and the format check is clean. It applies cleanly to your branch with `git apply`; your working tree is unchanged.
