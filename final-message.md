The task board is built: all 19 tasks are done and committed on `main`, and nothing is pushed. Start it with `dotnet run --project src/TaskBoard.AppHost` and open `http://localhost:5080`.

**Verified on the finished code**
- A fresh clone builds with no warnings, the format check passes, and no package has a known vulnerability.
- All 222 tests pass: 85 unit and 137 against real PostgreSQL.
- With an empty database, my own script passed 27 checks in Chrome through your `data-testid` names, and 3 more after a restart.
- The board and card dialog closely match the screenshots. Accessible names and text contrast passed on the 12 screen states I audited.

**Security review**
Separate reviewing agents went over the code in three rounds, and I fixed what they found, apart from the optional hardening listed below. The most serious problems:
- Simultaneous password guesses got past the 10-attempt lockout.
- A removed member's request that was already in progress still saved.
- A quick key press could overwrite someone else's card move.

The third round found one more lockout gap. I reproduced it with a test and fixed it, but that last fix had no further review. I skipped a second opinion from another vendor's model because the run was unattended.

**Before you run your automated check**
- On inputs, the test ids sit on the Fluent component, which `TASK.md` allows. A script has to fill the native input inside it; calling `fill` on the test-id element itself fails.
- The date field follows the browser's language, so an English (US) browser shows 12/31/2026 rather than 31/12/2026.

**Departures and additions**
- **Fluent components:** no deviations from the requirement. Drag and drop uses `FluentDragContainer` and `FluentDropZone`, because `FluentSortableList` downloads a script from `unpkg.com` while the app runs.
- **Pinned package:** `YamlDotNet` is set to 18.1.2, because the version Aspire brings in has a high-severity advisory.
- **Small addition:** if the filter hides a card you just added, a message says so.

**Your call**
- **Removing a member** happens at once, with no confirmation, and unassigns them from every card on the board. The spec doesn't ask for one; I can add it.
- **Assumptions:** the items marked **(A)** in `SPEC.md` are built as written and still await your confirmation.

**Not covered**
- I only tested in Chrome, not Firefox, Safari or touch devices.
- Before any production use:
  - Signing out doesn't invalidate a copied session cookie.
  - There is no per-IP rate limit.
  - HTTPS-only cookies and security headers aren't set up.
  - The lockout protection assumes a single server process.

---

## Review: request changes

No critical issues. There are two required fixes: one bug the recent fixes introduced, and missing regression tests for a browser fix.

**Scope:** nothing was staged, so I reviewed `4079d99..22e704f` (the last 8 commits: two rounds of security fixes plus docs). I read earlier code only where it touches these changes.

**Checks:**
- The build passes with `-warnaserror` and the format check is clean.
- All 222 tests pass (85 unit, 137 integration).
- The NuGet audit reports no vulnerable packages.
- Removing the sign-in turn-taking, the fresh account read or the membership re-check under the lock each makes tests fail, so those are covered.

### Required

**1. Choosing a just-removed list traps the card dialog** (`src/TaskBoard.Client/Cards/CardDialog.razor:157`, `src/TaskBoard.Web/Cards/UpdateCard.cs:48`)
This range changed the response from 404 to 409, and the dialog treats every 409 as "someone else changed this card". In the browser, Save and Remove card were both disabled. The only way forward, "Reload card", threw away the typed description, although the card itself had not changed.

This fix worked in the browser; the text survived and saved to another list:
```csharp
_stale = result.Status == System.Net.HttpStatusCode.Conflict && result.Error != CardMessages.ListRemoved;
if (result.Error == CardMessages.ListRemoved)
  _board = (await Api.GetAsync<BoardDto>($"api/boards/{_board.Id}")).Value ?? _board;
```

**2. The queued-move fix has no test that would catch its removal** (`src/TaskBoard.Client/Boards/BoardPage.razor:280`)
I replaced `_moveVersions.ToSend(cardId, seen)` with the card's current version, which brings the lost update back. All 222 tests still passed, because only the `MoveVersions` helper is tested. The other browser fixes (sign-in, sign-out, session loading) have no tests either, and `SPEC.md` §7 asks for a failing test first on bug fixes.

**Fix:** move the queue (`_sending`, `_generation`, `_moveVersions`) into a plain class that takes send and re-read delegates, and test it there. `Session` can be tested with a fake `HttpMessageHandler`. Neither is a browser test.

### Optional

- **Outdated code example** (`SPEC.md:187`): the style example checks membership and writes without the board lock, which is the race this range fixed. Update it to use `LockForMemberAsync`. The same section asks for `.razor.cs` files and isolated CSS, and no component has either.
- **No size limit on sign-in input** (`src/TaskBoard.Web/Auth/AuthEndpoints.cs:31`): an anonymous request with a 29 MB email was processed (401 after 0.54 s). Reject over-long email and password before the lookup.
- **Untested sign-in safeguards** (`AuthEndpoints.cs:42-47`): removing the dummy password hash or the locked-account early return leaves all integration tests green. A counting password hasher, registered through the new `configure` hook, would cover both.

### Nits

- `UpdateCard.cs:22-23`: a NUL character in a description gets the "at most N characters" message.
- `src/TaskBoard.Client/Auth/Session.cs:27,53`: `JsonException` isn't caught, unlike in `ApiClient`.
- `src/TaskBoard.Client/wwwroot/index.html:21`: this is a plain `<a>`, but `SPEC.md` §12 says there are no Fluent UI deviations to report.
- `tests/TaskBoard.IntegrationTests/ConcurrencyTests.cs:29-39`: if no lock wait appears within about 5 s, the helper commits anyway. It should fail, or a slow machine could pass without testing the race.

### Already there before these commits

| Issue | Evidence | Suggested fix |
|---|---|---|
| A list rename that finishes while a move is in flight leaves the page showing the old card order (`BoardPage.razor:176-186`, `287-289`) | Reproduced: page and server disagreed | Re-read after the move if the board was read while it was pending |
| A move while the server is unreachable replaces the whole board with "Board not available" (`BoardPage.razor:116-120`) | Reproduced | Keep the last board read and show the error over it |
| Reordering writes one `UPDATE` per shifted card while holding the board lock (`CardOrdering.cs:27-34`) | 33 / 122 / 880 ms for 10 / 100 / 1000 cards | Fine for small teams; batch it if lists grow |

The archived-cards list also has no paging (`ArchivedCards.cs:24`), and it only grows.

### By axis

| Axis | Result |
|---|---|
| Correctness | Required 1 and 2 |
| Readability | Clear names and useful comments; nits only |
| Architecture | `LockForMemberAsync` is a good single place for the re-check; the page logic needs extracting (Required 2) |
| Security | The board endpoints I read all check membership and scope IDs to the board; one hardening item |
| Performance | No regression found |

**The sign-in queue is a reasonable trade-off.** Behind 500 attempts on one address, a request for that address waited 40 s (8 s without the queue). Another account waited 0.12 s (8 s without it).

I ran the experiments in a scratch clone with a throwaway database, then removed both. Your checkout and data volume were not touched.
