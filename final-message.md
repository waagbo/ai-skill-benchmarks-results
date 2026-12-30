Comments, viewers and live updates are built and committed on `feature/comments-viewers-live-updates`. All 17 tasks are done, nothing is pushed, and all 12 success criteria in the spec pass. The results are recorded at the end of `tasks/plan.md`.

**Before you deploy, back up the database.** The upgrade turns every Member into an Editor, and the V1 app can't read an upgraded database.

**Verification**
- **Tests:** they went from 97 unit and 109 integration to 167 and 150, all passing, with no build warnings and a clean format check. None were removed or skipped. A few V1 expectations changed because the behaviour did (Editor, Dave in member lists, the new 403 message).
- **Upgrade:** I upgraded a database made by running the V1 app. All 75 rows were kept, only Dave's two were added, and a V1 sign-in still worked.
- **Fresh clone:** it started with just `dotnet run`, and an open board caught up after the whole AppHost was stopped and started.
- **Reviews:** the review of roles and the upgrade found no permission or data-loss problem. The review of comments and live updates found six defects, including a stale card dialog, typed text lost in a rare case and two session problems. All six are fixed.

**Choices I made while building, beyond what you approved**
- The **Sign in** link on a signed-out board opens a new tab, so typed text stays where it is.
- Opening a board after your session has already expired goes straight to sign-in, as in V1.
- The card dialog now has a margin and scrolls, because comments make it taller than the window.
- Background fetches of the board and open windows get 4 seconds; the 2.5 seconds applies to the change check.

**Limits to know about**
- An action that times out after 10 seconds may still have reached the server, so trying again could add a card or comment twice.
- As in V1, an open tab acts as whoever signed in last in that browser. If someone else signs in through that new tab, text left in the old one would be sent as them.
- I tested only in headless Chrome and compared screenshots by eye. I didn't test a tab left hidden for a long time, where browsers slow down timers.

---

## Review: comments, viewers and live updates (`8fcc367..3ed4ca8`)

**Verdict: request changes.** There are two Required fixes, both in how the client recovers from slow or failed requests. I found nothing Critical, and no security hole in the permission checks.

### Required

**1. A slow board fetch leaves the page blank for good** (correctness, regression)
`src/TaskBoard.Client/Pages/BoardPage.razor.cs:172` and `:179`

A background fetch that times out after 4 s still uses up its ticket. The original, successful response then counts as older and is thrown away. Each retry also times out.

| Board fetch delayed by | Result |
|---|---|
| 3 s, first load | loads |
| 7 s, first load | no lists and no message after 30 s (8 fetches) |
| 7 s, first load, V1 (`8fcc367`) | loads with one fetch |
| 5 s, board already shown | another user's new card never appears, with no warning |

This needs a large board or a slow link, but the failure is total and silent. Fix:

```csharp
if (board != BoardId || (background && !answered) || !_sync.Accepts(ticket, busy))
```

Also give the background board fetch more than 4 s. I tried this line with a 10 s limit in a scratch copy, and both failing cases then worked. A flat 10 s can slow recovery if the connection drops mid-fetch, so consider 4 s first and 10 s on retry (untested). Move the "unusable answers don't count" rule into `BoardSync` so it can be unit tested.

**2. Comments that fail to load are not retried** (correctness, spec)
`Components/CardComments.razor.cs:62-66`, with `Pages/BoardPage.razor.cs:155`

Open windows are only asked again when the board revision moves. I dropped one comments request on a settled page: 12 s later the dialog showed 0 of 2 comments and "The server cannot be reached". The spec says a lost connection recovers by itself. When a later refresh does succeed, the error stays on screen.

Fix: let a failed first load mark the followers as stale so the next check retries. Keep load errors in their own field and clear it on success. The Archived cards window has the same pattern, but it offers Reload.

### Optional

**3. A stored comment can be reported as "not sent"** (`CardComments.razor.cs:78`, `:96-97`)
`_text` is cleared only after both reloads. I made the user a viewer between the POST and the reload. The comment was listed and also shown under "What you typed was not sent". Clear it as soon as the POST succeeds. From reading, `InlineAdd` and `LabelPicker` have the same ordering.

**4. Missing tests.** I made these four breakages together, and all 317 tests still passed:

| Breakage | Missing test |
|---|---|
| `DeleteComment.cs:16`: drop `ArchivedAt == null` | deleting a comment on an archived card returns 404 |
| `BoardPage.razor.cs:178`: `busy = false` | a background answer waits for a drag or move |
| `BoardPage.razor.cs:186`: remove `KeepStranded` | typed text survives its list being removed |
| `CardDialog.razor.cs:47`: ignore drafts | an unfinished comment counts as unsaved |

The last three rules live in components. Your plan puts this kind of logic in `Client/State`, where it can be tested without adding a dependency.

**5. Repeated permission preamble** (architecture). Thirteen endpoints repeat lock, role, 404, 403 (for example `AddComment.cs:22-31`). One helper would make the check harder to forget.

**6. Comments are unbounded** (`ListComments.cs:25-29`). There is no paging, cap or posting limit, and an open dialog refetches them all on every board change. This is probably fine for small teams; I did not measure it.

### Nit
- `State/CardChanges.cs:20`: use `<=` so a late, older answer isn't treated as newer.
- `Components/InlineAdd.razor.cs:82`: if someone else renames a list, your untouched rename form counts as typed text.
- `BoardPage.razor.cs:201`: the "cannot be reached" bar stays after the board has caught up.
- `Data/BoardLock.cs:14`: `LockBoardAsync` now also bumps the revision; `BeginBoardChangeAsync` would say so.

The last three nits, and the first, come from reading only.

### By axis
- **Correctness:** findings 1–3.
- **Readability:** good. Names are clear and comments explain why.
- **Architecture:** follows the existing structure; see 4 and 5.
- **Security:** every change endpoint reads the role under the board lock. The background header can't extend a session. I found no raw SQL or HTML, no secrets in the diff, and no new or vulnerable packages.
- **Performance:** no N+1 queries; comment counts come from one grouped query.

For your information: deleted comments are kept, as the spec says, so a password pasted into one cannot be erased from the app.

### What I checked
Build had no warnings, 167 unit and 150 integration tests passed, and the format check was clean. Browser checks used headless Chrome and a throwaway database, with delays and drops injected. Two other suspicions did not hold up: dragging something in from outside doesn't freeze updates, and the dialog's List select survives other people's list changes.

Your checkout is unchanged. The reproduction scripts are in `/tmp/review-jo60/scripts`.
