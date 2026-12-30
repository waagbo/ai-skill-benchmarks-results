The task board is built: all 18 tasks are done and committed. On the final code, the build has no warnings, the format check passes and all 88 tests pass. Start it with `dotnet run --project src/TaskBoard.AppHost` and sign in at http://localhost:5080 as `alice@example.test` / `Passw0rd!`.

**Checked in the running app**
- A fresh clone, with an empty home folder, package cache and database volume, started with that one command.
- Data survived a restart and wasn't seeded again.
- All 24 `data-testid`s from `TASK.md` are there.
- Board and card dialog are close to the reference screenshots at 1440 px.
- The automated accessibility scan (axe) is clean on the screens it covered.

**Sign-in protection you asked for**
- Five wrong passwords lock the account for 15 minutes, and each client address is limited to 20 failures in 5 minutes.
- Sessions are held on the server, so signing out revokes a copied cookie.
- Passwords are stored as salted hashes, with cross-site request and browser security headers on top.
- The trade-off: anyone who knows an email address can lock that account for 15 minutes.
- I didn't add a second sign-in factor.

A separate security review found no critical or high issues, but two medium and three low ones, all now fixed with tests:
- Signing in over an existing session reused it.
- A removed member's queued write could still land.
- An identity check that ends sessions had been switched off.
- Some input caused server errors.
- Any host name was accepted.

**Where this differs from the spec or plan**
- **Dragging** uses `FluentDragContainer`. `FluentSortableList` downloads its script from `unpkg.com`, which the security policy blocks.
- **Aspire:** `Aspire.AppHost.Sdk`, named in the spec, is obsolete in Aspire 17, so I used the replacement packages and updated the spec.
- **Plain HTML:** a card is a clickable `div` around a Fluent button, and label chips and initials are plain elements.
- **Extra package:** I pinned `YamlDotNet` 18.1.2 because the version Aspire pulls in has a known high-severity vulnerability.
- **Delete board** is a trash icon in the board header; the reference doesn't show where it goes.

**Not checked**
- Firefox, Safari, touch dragging and a real screen reader.
- Running outside `Development`. There are no accounts there, and it needs HTTPS and a public host name set; see "Before using it for real" in `README.md`.

I removed the database volume with my test data, so your first run starts with clean seed data. Nothing is pushed.

---

## Review: Task Board V1 (`e95e4f3..f7bd065`)

**Verdict: request changes.** There is nothing Critical, but there are two Required items: a dialog behaviour that throws away a user's edits, and an authorization check that no test protects. The server side is otherwise careful: access checks go through one service, writes are re-checked under a board lock, and text input is validated.

In a scratch clone of `f7bd065`, the build (warnings as errors) and format check were clean, all 88 tests passed, and `dotnet list package --vulnerable` reported nothing. Your checkout is unchanged.

### Critical
None.

### Required

**1. Saving into a removed list discards the user's edits**
`src/TaskBoard.Client/Components/CardDialog.razor:145-148`
- **Problem:** every 409 is treated as "someone changed this card". If the chosen target list was removed, Save and Remove are disabled, and "Reload card" drops all unsaved edits.
- **Evidence:** the card itself hasn't changed. In a probe, the save into the removed list got 409, and the same version then saved into the current list with 204. The client behaviour is from reading the code.
- **Fix:** on a 409, re-read the board and card. If the card's version is unchanged, keep the edits, update `_board`, reset `_listId` to the card's list and leave Save enabled.

**2. Nothing tests that a card can't be moved to another board's list**
`src/TaskBoard.Web/Features/Cards/CardEndpoints.cs:110` and `:228`
- **Problem:** the code is correct, but I removed `&& l.BoardId == boardId` from each line in turn and all 88 tests still passed. A later refactor could let a member of one board push cards onto a board they can't see.
- **Fix:** add an integration test that creates two boards, then tries both `PUT` and `/move` with the other board's list ID. Expect 404 and an unchanged target board.

### Optional

**3. A trailing slash skips the fresh-session protection**
`Features/Auth/PresentedSession.cs:20`
- After signing in as Alice and then as Bob via `/api/auth/sign-in/`, a copy of Alice's old cookie returned **Bob's** account. Without the slash it returned 401.
- Exploiting it is hard, because your client never adds the slash and cross-site requests are blocked.
- **Fix:** compare `Path.Value?.TrimEnd('/')`, or attach this behaviour to the endpoint instead of matching the path, and add a test.

**4. Every signed-in request rewrites the session row, static files included**
`Features/Auth/AuthSetup.cs:33`, `Program.cs:52`
- Fetching `app.css` or `blazor.webassembly.js` updated the session in the database and sent `Set-Cookie`, because the security stamp is checked on every request.
- **Fix:** call `app.UseRouting()` after `UseSecurityHeaders()`, and add `.ShortCircuit()` to `MapStaticAssets()`.
- I tried this: those two files stopped touching the session, the CSP header stayed, and the integration tests passed. `/` and client routes still renew it.

**5. Other guards with no test**
Each of these also survived being broken:
- The 8-hour session limit (`DatabaseTicketStore.cs:46`).
- The per-address 429 on sign-in (`AuthEndpoints.cs:42`). The limiter class is tested, but not its use.
- The drag placeholder side (`DragState.cs:41`). No test project references the client.

**6. A failed reload blanks the page**
- `Pages/Board.razor:222` sets `_board = null` on any failure, so one network error removes the whole board. Keep the old board and show the message.
- `Layout/MainLayout.razor:25` renders nothing if `/me` fails with anything other than 401. Show an error with a retry.

**7. Card rendering grows quadratically with list size**
`Components/CardTile.razor:5,75-80`
- Each card rebuilds its sibling ID list several times per render and joins it into a `@key`. In a 200-card list that is about 1.5 MB of key strings per board render, including while filtering or dragging.
- **Fix:** compute the order and key once in `BoardColumn` and pass them down. This is an estimate from the code; I didn't profile it.

**8. Add forms have no busy guard**
`BoardColumn.razor:105`, `Board.razor:152`, `Boards.razor:52`
- Pressing Enter twice quickly would probably create duplicates (not reproduced). The card dialog's `_busy` flag is the pattern to copy.

### Nit
- `Shared/CardOrder.cs:33`: the nested ternary with an `is var` pattern is hard to read. Split it into `if` statements.
- `Features/Boards/BoardLock.cs:34`: `order.ToList()` runs inside the loop. Build a position lookup once.
- `Program.cs:42`: `UseExceptionHandler` clears response headers, so production 500s likely lack the security headers (from reading, not tested).

### FYI
- Board and archive responses have no paging or card limits. That is reasonable for small teams.
- The integration tests share the seeded board, so one failing test can cause another to fail. It happened while I was breaking the owner check, which is itself covered.

### Not checked
I didn't run the UI in a browser, so layout against the reference screenshots, accessibility, dragging and persistence across a restart are unverified. I also didn't check the migrations against the model.
