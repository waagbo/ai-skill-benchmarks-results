All 16 tasks are done: the eleven features in `TASK.md` are built and committed on `main` (20 commits, not pushed). The last build has no warnings, the format check passes and all 191 tests pass (none existed before).

Start it with `dotnet run --project src/TaskBoard.AppHost`, then sign in at `http://localhost:5080` as `alice@example.test` with password `Passw0rd!`.

**How it was checked**
- A script walked the verification contract in Chrome using the `data-testid` attributes, and it passed. It isn't your checker.
- A fresh clone started on an empty database, and the data survived a restart.
- A second reviewer found no permission or cross-board hole, but five other defects, all now fixed. The worst: Escape in a checklist field closed the card dialog and lost unsaved input.

**Where I deviated from Fluent UI** (`TASK.md` asks for this)
- **Cards:** the library has no clickable card, so a card is a plain element. Its title is a Fluent button, for keyboard use.
- **Crash banner:** its "Reload" link is plain HTML, so it works when the app has failed.
- **Escape:** a short script makes Escape close an open list or small form instead of the whole dialog.

**Changes from the spec and plan**
- Aspire 17.0.2 marks `Aspire.AppHost.Sdk` as obsolete, so I used its replacement packages.
- I pinned `YamlDotNet` 18.1.2, because the version Aspire brings in has a known high-severity vulnerability.

**Differences from the screenshots**
- The board header also has "Archived cards" and, for the owner, a delete-board icon.
- A dragged card isn't tilted with a blue border; the drop position is shown with a dashed outline.
- The dropdown and date field look like Fluent controls rather than the browser's own.

**Not verified**
- **A truly clean machine:** a build with an empty package cache worked, but the start used packages and the PostgreSQL image already on this machine.
- **Browsers and assistive technology:** I tested only Chrome, with no screen reader or touch.

**Small things you might want changed**
- Closing the browser signs you out, since there's no "remember me".
- A name typed under "New label" is dropped on Save unless you press "Create label".
- A page served from another port on `localhost` could sign a user out, though it couldn't read or change board data.

I removed the test database volume, so your first start seeds fresh data.

---

# Review: Task board V1 (`main` at `f2343b2`)

**Verdict: request changes.** I found nothing Critical, and four small Required items. There were no staged or uncommitted changes and no feature branch, so I reviewed the whole app against `TASK.md` and `SPEC.md`.

**Checks on a scratch clone:**
- The build has no warnings and the format check passes.
- All 191 tests pass.
- NuGet reports no vulnerable packages.
- I deliberately broke 7 server guards one at a time, and the tests caught 5.

Your checkout is unchanged.

## Required

**1. Some malformed input returns 500 instead of a validation error** (correctness)

All three of these returned 500 against the real API:

| Request | Cause |
|---|---|
| Card save with `"checklist":[null]` | `i.Text` dereferences null at `src/TaskBoard.Shared/CardValidation.cs:18` |
| Card title containing `\u0000` | passes `TextRules.Required` (`src/TaskBoard.Shared/TextRules.cs:14`), then the save fails |
| List name containing `\u0000` | same |

*Fix:* use `i is null || …` in the checklist check. Reject `\0` in `TextRules.Required` and in the description check, and add a test for each case.

**2. No test stops a card being restored into another board's list** (security, test gap)

The guard at `src/TaskBoard.Server/Features/Cards/ArchiveEndpoints.cs:80` is correct today. With `&& l.BoardId == boardId` removed, all 191 tests still passed. A later regression would let a member write a card into a board they may not belong to.

*Fix:* archive a card, restore it with a list ID from a second board, expect 409, and check that the card is still archived.

**3. No test checks that removed checklist items stay off the board** (test gap)

With the filter at `src/TaskBoard.Server/Features/Boards/BoardEndpoints.cs:37` removed, all tests still passed. Removed items would then count in the progress shown on cards.

*Fix:* remove an item, read `/api/boards/{id}`, and check that the item is gone.

**4. A late response can replace a newer board** (correctness)

`LoadAsync` at `src/TaskBoard.Client/Services/BoardState.cs:76` accepts responses in whatever order they arrive. I opened board A and then B, answered B first, and the state ended up showing A. The page would then sit on "Loading…", because `board.Id != BoardId`. Two quick reloads of one board can likewise leave older data on screen.

*Fix:*
```csharp
var load = ++_latestLoad;
var (board, error) = await api.TryGetAsync<BoardDto>($"api/boards/{boardId}");
if (load != _latestLoad) return;
```

## Optional

- **You can conflict with yourself** (from reading the code, not reproduced): a second move of a card before the board reloads sends the old version (`BoardState.cs:63`). The user would be told "Someone else has changed this card". Block further moves while one is in flight.
- **Expired session loses dialog input:** any 401 forces a full page load of the sign-in page (`BoardApi.cs:72`), so unsaved card edits are lost and there is no return path.
- **No limit on item counts:** one save with 20,000 checklist items was accepted, and the board response grew to 1.4 MB for every member. A cap would change the spec, so it's your call.
- **Lock taken before the membership check:** adding a list or label, and adding or removing a member, lock the board row first (`ListEndpoints.cs:28`, `LabelEndpoints.cs:31`, `MemberEndpoints.cs:22,44`). A signed-in non-member who knows the board ID can briefly hold up its writes. Check access, then lock.
- **Possible render crash:** `CardTile.razor:10` uses `Labels.First`. The board is read with split queries and no snapshot (`BoardEndpoints.cs:38`), so a label created mid-read could be missing. Other components already use `FirstOrDefault` with `OfType`; do the same here.
- **No security headers** (`Program.cs:32`): there is no CSP, `X-Frame-Options` or `nosniff`. This matters little while the app is development-only, but add them before any deployment.
- **Archived list has no paging** (`ArchiveEndpoints.cs:28`): it only grows, since nothing is deleted. Fine at V1 scale.

## By axis

| Axis | Assessment |
|---|---|
| Correctness | Good. Conflict handling is consistent; items 1 and 4 are the gaps |
| Readability | Good. Small files, clear names, comments that explain why |
| Architecture | Good. All board access goes through `BoardAccess`, and rules are kept apart in `Shared` |
| Security | No access-control hole found. The only password I saw is the documented development seed |
| Performance | Nothing that needs action at small-team scale. I did not measure load or rendering times |

## Not verified

I did not run the app in a browser, so drag and drop, keyboard use, the match with `reference/` and persistence across a restart are unchecked here. The repository has no browser tests (as the spec says), so the 191 passing tests don't cover the UI.

I can fix the four Required items with their tests if you like.
