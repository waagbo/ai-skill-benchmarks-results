# Implementation Plan: Comments, viewers and live updates

Source spec: SPEC-comments-viewers-live-updates.md

## Overview

Add the three features of `FOLLOW-UP.md` to the V1 task board and upgrade existing databases without
losing data. Build order as in the spec: roles and upgrade, then comments, then live updates. Vertical
slices, test first, one commit per task. The V1 plan and its results are in `tasks/archive/`.

Starting point (8fcc367): build without warnings, 97 unit and 109 integration tests pass, format clean.

## Architecture decisions

- **Permissions in one place.** `Domain/BoardPermissions` says what each role may do. A change takes the
  board lock, reads the role under it, and answers 404 (not a member) or 403 (viewer) before it looks at
  versions or input.
- **Upgrade.** Three new migrations: `Member` becomes `Editor` (roles are stored as text), the comments
  table, the board revision. The two V1 migrations are not touched.
- **Comments** have their own endpoints and never touch the card's version. Deleting sets `DeletedAt`.
- **Revision.** `Boards.Revision` goes up inside `BoardLock`, in the same transaction as the change, so a
  refused change does not raise it. `GET /api/boards/{id}/revision` is checked every 2 seconds; the board
  is fetched only when the number has moved.
- **One consistent board.** The board is read in one repeatable-read transaction, so a fetch never shows
  half of a change.
- **No step backwards.** A response that arrives late, after a newer one or after a drag, is dropped.
- **Background requests** carry a header. The session store does not count them as use.
- **Client logic** (when to apply an update, when the dialog updates or warns, what typed text is
  stranded) is plain C# in `Client/State`, unit tested.

## Decisions the spec leaves open (approval accepts these)

1. **Dave and a missing board.** *Website relaunch* means the oldest board of that name owned by Alice.
   If it is deleted or absent, neither the account nor the membership is created.
2. **Typed text that can no longer be sent** is shown in read-only boxes that can be copied, with the
   reason and a Close button: in the card dialog if one is open, else above the board. This also covers a
   half-typed new card or list, not only the dialog.
3. **Card archived by someone else** while its dialog is open and nothing is typed: the dialog says so and
   waits for Close. It does not vanish by itself.
4. **Signed out on the board page.** Also an action the user takes after the session ended shows the
   sign-in offer instead of navigating away as in V1, so typed text is not lost. Other pages are unchanged.
5. **403 message.** "Only the board's owner can do that." no longer fits viewers. It becomes "You are not
   allowed to do that on this board."
6. **Time limits.** A background check is given up after 2.5 seconds, a user action after 10 seconds with
   the V1 "cannot be reached" message.
7. **Roles over the API.** Adding a member requires a role. Only `Editor` and `Viewer` are accepted.

## High-risk changes (approval is the sign-off for these)

| Task | Change | Why it matters |
|---|---|---|
| 1 | Data migration: every `Member` becomes `Editor` | One-way in practice: the V1 app cannot read an upgraded database. Back up a real one first. I only run it on throwaway databases. |
| 2–4 | Who may change what | Permission rules on every endpoint |
| 5 | Creates an account with the published seed password | `Development` only |
| 13 | Which requests keep a session alive | Authentication |

## How every task is run

- Failing test first, then code. UI markup has no automated test (no browser tests in the repository); its
  logic is unit tested and the screen is checked with throwaway browser scripts kept outside the repo,
  driving the installed Chrome.
- Before each commit: `dotnet build TaskBoard.slnx` (no warnings), `dotnet test TaskBoard.slnx`,
  `dotnet format TaskBoard.slnx --verify-no-changes`.
- Commits go on a new branch `feature/comments-viewers-live-updates`. Nothing is pushed.
- No new dependencies. The `data-testid` attributes are added by the task that creates the element.
- Checkpoints are checks I run; the build does not stop at them.

## Tasks

Sizes: S 1–2 files, M 3–5 (tests not counted). Tasks 2 and 3 make the same small edit in more files.

### Phase 1: Roles and upgrade

**Task 1: Member becomes Editor, and V1 data survives** (M) · depends on: none · **high risk: data migration**
- [x] `BoardRole` is Owner, Editor, Viewer; the seed and members list say Editor
- [x] A database at the V1 schema, filled with V1 data (archived card, removed list, deleted board,
      session), starts in the new app with every row kept and every Member an Editor
- [x] A second start changes nothing; the V1 migrations are unchanged
- Verify: new `UpgradeTests`. Files: `Contracts/Shared.cs`, migration, `DevelopmentSeed`

**Task 2: A viewer cannot change cards** (M) · depends on: 1 · **high risk: permissions**
- [x] Add, save, move, archive and restore give a viewer 403 and change nothing; non-members still 404
- [x] The role is read under the board lock
- Verify: unit tests for the rules, integration tests. Files: `BoardPermissions`, `Data`, `Features/Cards`,
  `ErrorMessages`

**Task 3: A viewer cannot change lists or labels** (M) · depends on: 2 · **high risk: permissions**
- [x] Add, rename, move and remove list, create and rename label give a viewer 403
- [x] One test calls every endpoint as a viewer with real ids: changes 403 and nothing changed, reads 200;
      it fails when a new endpoint is missing from it
- Verify: integration tests. Files: `Features/Lists`, `Features/Labels`, `AccessTests`

**Task 4: The Owner chooses and changes roles** (M) · depends on: 3 · **high risk: permissions**
- [x] Members dialog: Editor/Viewer when adding (Editor preselected) and per member; not for the Owner
- [x] Only the Owner may; nobody can be made Owner; the Owner's role cannot change; cards are untouched
- Verify: integration tests; browser. Files: `Features/Members`, contracts, `MembersDialog`

**Task 5: Dave in Development** (S) · depends on: 1
- [x] An empty database gets the V1 seed plus Dave as viewer
- [x] An existing database without Dave gets account and membership together; with Dave nothing changes,
      also after the Owner removed him or made him Editor; other environments get nothing
- Verify: integration tests. Files: `DevelopmentSeed`, `DatabaseStartup`

**Task 6: A viewer's board** (M) · depends on: 4
- [x] No add, rename, move or remove control for lists and cards, and no dragging; no Restore
- [x] Filter, Members and Archived cards still work; `data-testid`s of controls are absent
- Verify: browser as Dave. Files: `ListColumn`, `BoardPage`, `ArchivedCardsDialog`

**Task 7: A viewer's card dialog** (M) · depends on: 6
- [x] All values as text with a Close button, as `card-dialog`; no inputs, Save or Remove card
- [x] No `card-dialog-title`, `-description`, `-list`, `-save` or `-remove`
- Verify: browser as Dave. Files: `Components/CardView`, `CardDialog`, CSS

**Checkpoint A:** build, tests, format; a fresh-context security review of tasks 1–5 has no open findings.

### Phase 2: Comments

**Task 8: Store and list comments** (M) · depends on: 3
- [x] Editors and the Owner post 1–2,000 characters of plain text, line breaks kept; viewers 403,
      non-members and archived cards 404
- [x] Listed oldest first with author name and time, also after the author left the board; the card's
      version does not change
- Verify: unit tests for the limits, integration tests. Files: `Data` (entity, migration), `Features/Comments`

**Task 9: Comments in the card dialog** (M) · depends on: 7, 8
- [x] Below the Save row: author, `28 Dec 2026, 14:05` in the browser's time zone, text with line breaks
- [x] Submit stores at once; the dialog stays open and unsaved edits stay. Viewers only read
- [x] `comment`, `comment-input`, `comment-submit`
- Verify: unit test for the date text; browser. Files: `Components/CardComments`, `CardDialog`, `CardView`

**Task 10: Delete a comment** (M) · depends on: 9 · **high risk: permissions**
- [x] Editors delete their own, the Owner any, viewers none (403); asks for confirmation; no Save needed
- [x] The comment leaves the app and stays in the database
- Verify: unit and integration tests; browser. Files: `BoardPermissions`, `Features/Comments`, `CardComments`

**Task 11: Comment count and seed comments** (M) · depends on: 5, 10
- [x] Cards with comments show an icon and the number; `card-comment-count` holds only the number
- [x] Deleted comments are not counted; archived cards keep their comments on restore
- [x] An empty database gets the two comments; an existing one gets none
- Verify: integration tests; browser; screenshot against `card.png`. Files: `GetBoard`, `CardTile`,
  `DevelopmentSeed`

**Checkpoint B:** Bob comments, restarts, sees it; Alice deletes it; Dave only reads.

### Phase 3: Live updates

**Task 12: Board revision** (M) · depends on: 11
- [x] Every change endpoint raises the revision; a refused change does not; adding Dave at startup does
- [x] `revision` endpoint: 404 for non-members and deleted boards; the board response carries the number
- Verify: integration test over every change endpoint. Files: `BoardLock`, migration, `Features/Boards`

**Task 13: Background requests are not use** (S) · depends on: 12 · **high risk: sessions**
- [x] Marked requests leave "last seen" alone and get 401 once the session has ended
- [x] Unmarked requests extend the session as before
- Verify: integration tests with a controlled clock. Files: `DatabaseTicketStore`, `Contracts/Auth.cs`

**Task 14: An open board updates itself** (M) · depends on: 13
- [x] Changes by others, roles included, show within 5 seconds; filter, scroll, windows and typed text stay
- [x] An update during a drag waits for the drop; a late response never replaces a newer board
- [x] Server gone: the board stays and catches up by itself. Access lost: "no longer available". Session
      ended: says so and offers sign-in without navigating
- Verify: unit tests for when to apply; two browser sessions; stop and start the server.
  Files: `Client/State/BoardSync`, `ApiClient`, `BoardPage`, `ErrorMessages`

**Task 15: Open windows follow** (M) · depends on: 14
- [x] Card dialog with nothing unsaved shows new values; with unsaved input it keeps it, says someone else
      changed the card and offers **Reload**, which keeps a comment being written
- [x] Unsaved input includes an unfinished comment, checklist item and label name
- [x] New and deleted comments appear; the Archived cards window refreshes
- Verify: unit tests for update-or-warn; two browser sessions, also typing while changes arrive.
  Files: `Client/State` (`CardEdit`, `Drafts`), `CardDialog`, `CardComments`, `ArchivedCardsDialog`

**Task 16: Typed text that can no longer be sent** (M) · depends on: 15
- [x] Card archived, list removed, became viewer, or lost access: the text stays with the reason until
      closed; it can be copied, not sent
- Verify: unit tests for what is stranded and why; each of the four cases in two browser sessions.
  Files: `Drafts`, `Components/UnsentText`, `BoardPage`, `CardDialog`, `InlineAdd`

**Checkpoint C:** a fresh-context security and correctness review of tasks 12–16 has no open findings.

### Phase 4: Acceptance

**Task 17: Check the success criteria** (M) · depends on: all
- [x] Criteria 1–12 checked and recorded here, including the V1 criteria and a fresh clone
- [x] Upgrade of a database made by running the V1 app itself (from 8fcc367)
- [x] Every `data-testid` of both contracts verified; the spec's Status line set to implemented
- Verify: full test run, two or three browser sessions, screenshots. Files: fixes only

## Risks and mitigations

| Risk | Impact | Mitigation |
|---|---|---|
| A focused Fluent input keeps showing its old value (seen in V1) | High | Recreate only inputs whose value changed; check in the browser |
| An update lands between a keystroke and the dialog noticing it | High | Decide at the moment of applying, not when the request starts; type during updates |
| Re-rendering moved lists takes focus from an open form | Medium | Check in the browser; the text must survive |
| A stopped server hangs or answers 502/503 instead of refusing | Medium | Time limit; treat both as unreachable |
| Sign-in may not survive a restart if ASP.NET's key folder is lost | Low | Keys live in the home directory by default; checked in Task 17 |

## Open questions

None beyond the decisions above. The spec's two open questions use their defaults.

## Results (Task 17)

Checked on commit 2953dd4. "Fresh clone" means a new clone with an empty package cache, an empty home
directory and no database volume; the `postgres:18.6` image was already on the machine. Browser checks used
throwaway scripts and headless Chrome, with two or three sessions.

| # | Success criterion | Result | How it was checked |
|---|---|---|---|
| 1 | V1 database keeps its data, Members become Editors, Dave added; second start changes nothing | Pass | Database made by running the V1 app (8fcc367), then opened: 75 rows kept, only Dave's 2 added; V1 sign-in cookie still works. Upgrade tests |
| 2 | Empty database gets exactly the seed data | Pass | Integration tests |
| 3 | Both verification contracts | Pass | Fresh clone for `dotnet run` and `:5080`; browser walk through every `data-testid` |
| 4 | A comment is stored without Save and survives a restart | Pass | Browser, restart |
| 5 | Delete own; Owner any; count follows in other sessions | Pass | Integration tests; browser |
| 6 | Dave changes nothing; 403 on every change | Pass | Browser as Dave; a test calling every endpoint as a viewer |
| 7 | Only the Owner manages members and deletes the board | Pass | Integration tests |
| 8 | Changes show within 5 seconds, roles too | Pass | Browser: about 2 seconds or less |
| 9 | Board catches up after the server was stopped | Pass | Whole AppHost stopped and started; also a server that hangs |
| 10 | Unsaved input stays, message, Reload | Pass | Unit tests; browser, also typing while changes arrive |
| 11 | V1 criteria still hold (layout for criterion 10) | Pass | Tests; browser; screenshots compared by eye with `board.png` and `card.png` |
| 12 | No warnings, tests and format pass | Pass | 167 unit and 150 integration tests (V1: 97 and 109) |

### Changes from the plan

- A background check of the revision is given up after 2.5 seconds, as planned; fetching the board and the
  data of open windows gets 4 seconds.
- The **Sign in** link of a signed-out board opens a new tab, so that the typed text stays.
- A board that has not been shown yet on an ended session goes to sign-in, as in V1.
- The card dialog is given more room: a margin and its own scrolling, now that comments make it tall.

### Reviews

Two fresh-context reviews. Roles and upgrade: one low finding (V1 cannot open a board with a viewer after a
rollback; noted in the migration). Comments and live updates: six defects, five reproduced in the browser and
one in a unit test, all fixed in 2953dd4.

### Accepted limits

- The upgrade is one-way in practice: V1 cannot read the new roles.
- A change that is given up after 10 seconds may still have reached the server; trying again can repeat it.
- As in V1, a tab left open acts as whoever signed in last in that browser.
- Only checked in headless Chrome. Not checked: a tab hidden for a long time, where browsers slow timers.

### Departures from the Fluent component rule

None added. The V1 departure (the reload link of the crash banner) stands.
