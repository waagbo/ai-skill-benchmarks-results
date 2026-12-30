# Implementation Plan: Task Board V1

Source spec: SPEC.md

## Overview

Build the task board in `SPEC.md` (with the contract and seed data in `TASK.md`) on an empty repository:
Aspire AppHost, ASP.NET Core minimal APIs, PostgreSQL through EF Core, and a Blazor WebAssembly client
with Fluent UI. Work goes in vertical slices, test first, one commit per task.

## Architecture decisions

- **Dragging: `FluentDragContainer` + `FluentDropZone`.** Both options were tried in a throwaway app.
  `FluentSortableList` downloads SortableJS from `unpkg.com` while the app runs. The download failed here,
  it breaks the spec's script policy, and it needs internet access. Hosting SortableJS ourselves would add
  a dependency. The native pair loads no outside script, and moves within a list, across lists and into an
  empty list worked in headless Chromium with both one-step and stepped mouse drags.
- **Drop position.** The events name the target card but not the pointer position. Dragging downwards in
  the same list puts the card after the target; otherwise before it. Dropping on a list's free space puts
  it at the end. The API takes `listId` and `beforeCardId`, so it also works while cards are filtered.
- **Sessions.** Cookie authentication with an `ITicketStore` in PostgreSQL.
- **Card versions.** An explicit `Version` column. PostgreSQL's `xmin` would change when neighbours are
  renumbered, which the spec forbids.
- **Ordering.** Integer positions, renumbered inside a transaction that locks the board row (changed
  from the list row in Task 9, so a move between two lists cannot deadlock). Adding, moving, restoring
  and removing a list all take that lock, so a list cannot be removed while a card arrives.
- **Nothing is deleted.** `ArchivedAt` on cards, `RemovedAt` on lists, `DeletedAt` on boards.
- **Client.** One endpoint returns the whole board. Filtering, overdue, progress and drop position are
  plain C# classes in `Client/State`, unit tested. The client culture is `en-GB` (dates as in `card.png`).

## Decisions the spec leaves open (approval accepts these)

1. **Seed text.** *Design the pricing page* gets the description and five items shown in `card.png`. Other
   checklists get neutral item names with the counts from `TASK.md`. No other descriptions.
2. **Length limits** (characters): board and list name 100, card title 200, description 10,000, checklist
   item 200, label name 50. A card holds at most 100 checklist items.
3. **The card under the pointer.** With native dragging the browser draws it. The dashed placeholder will
   match the annotated reference; the tilt and blue outline may not. Task 10 tries, and the final report
   says what was achieved.

## Supporting packages (approval covers these)

The spec's stack needs these packages, which it does not name:
`Microsoft.AspNetCore.Components.WebAssembly` and `.WebAssembly.Server`,
`Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Aspire.Hosting.PostgreSQL`, `Aspire.Hosting.Dotnet` (added in Task 1:
Aspire 17 deprecates its built-in way to add a project),
`Aspire.Npgsql.EntityFrameworkCore.PostgreSQL`, `Microsoft.EntityFrameworkCore.Design`, the `dotnet-ef`
local tool, `Microsoft.NET.Test.Sdk`, `xunit.runner.visualstudio`, and the standard ServiceDefaults set
(`Microsoft.Extensions.Http.Resilience`, `Microsoft.Extensions.ServiceDiscovery`, `OpenTelemetry.*`).
Anything beyond this list and the spec is asked about first.

## How every task is run

- Failing test first, then code. UI markup has no automated test (the spec excludes browser tests); its
  logic is unit tested and the screen is checked with throwaway browser scripts kept outside the repo.
- Before each commit: `dotnet build TaskBoard.slnx` (no warnings), `dotnet test TaskBoard.slnx`,
  `dotnet format TaskBoard.slnx --verify-no-changes`.
- Commits go on branch `feature/task-board-v1`. Nothing is pushed.
- The `data-testid` attributes from `TASK.md` are added by the task that creates the element.
- Checkpoints are checks I run; the build does not stop at them.

## Tasks

Sizes: S 1–2 files, M 3–5, L more (only the scaffold).

### Phase 1: Foundation

**Task 1: Walking skeleton** (L, scaffold) · depends on: none
- [x] `dotnet run --project src/TaskBoard.AppHost` starts PostgreSQL (data volume) and the web app; a
      Fluent UI page answers on `http://localhost:5080` without a development certificate
- [x] Solution layout, `global.json`, central package versions, warnings as errors as in the spec
- [x] An integration test starts the app against a Testcontainers PostgreSQL and gets a healthy response
- Verify: run the AppHost and open the page. Files: solution files, `AppHost`, `ServiceDefaults`, `Web`,
  `Client`, `Contracts`, both test projects

**Task 2: Schema and seed data** (M) · depends on: 1
- [x] A migration creates the schema and is applied at startup
- [x] An empty `Development` database gets exactly the seed data; a restart adds nothing; other
      environments get no seed
- [x] Passwords are hashed with PBKDF2-HMAC-SHA512, 210,000 iterations
- Verify: integration tests. Files: `Web/Data/*`, `IntegrationTests`

**Task 3: Sign-in API and sessions** (M) · depends on: 2 · **high risk: authentication**
- [x] Login, logout and current-user endpoints; one generic error; every other data endpoint returns 401
- [x] The HttpOnly, SameSite=Strict cookie holds only a session id; after logout the old cookie is refused
- [x] Sessions end after 8 hours idle and 24 hours in total
- Verify: integration and unit tests. Files: `Web/Features/Auth/*`, `Web/Program.cs`

**Task 4: Sign-in hardening** (M) · depends on: 3 · **high risk: authentication**
- [x] Lockout for 5 minutes after 5 failures (same response); 100 attempts a minute per address
- [x] State-changing requests without the custom header are refused; no CORS
- [x] Security headers and script policy; outside `Development` a Secure `__Host-` cookie and HSTS
- Verify: integration tests; the Blazor app still loads with no policy errors. Files: `Web/Security/*`

**Task 5: Sign-in page and sign-out** (M) · depends on: 4 · **high risk: authentication**
- [x] Signed out, only the sign-in page is usable; a deep link returns there after sign-in (local paths only)
- [x] The header shows the user's avatar and *Sign out*
- Verify: unit test for the return-path rule; sign in and out in the browser. Files: `Client/Pages`,
  `Client/Services`, `Client/Components/AppHeader`

**Checkpoint A:** build, tests and format pass; a fresh-context security review of tasks 3–5 has no open
findings.

### Phase 2: Board

**Task 6: Board overview and new board** (M) · depends on: 5
- [x] A tile per board the user belongs to; creating one makes the creator its only Owner, with no lists
      or labels
- Verify: integration tests for who sees what; browser. Files: `Features/Boards`, `Pages/Overview`, contracts

**Task 7: Board view with lists and card titles** (M) · depends on: 6 · **high risk: access control**
- [x] The board page shows lists in order, with visible card counts and card titles
- [x] A non-member gets 404, even with real ids
- Verify: integration tests with Carol. Files: `Features/Boards`, `Pages/Board`, `Components/ListColumn`

**Task 8: Card face and board header** (M) · depends on: 7
- [x] Labels with colour and name, due date and overdue badge, checklist progress, assignee avatars
- [x] At 1440×700 the board matches `board.png`
- Verify: unit tests for overdue, date text and progress; screenshot comparison. Files:
  `Components/CardTile`, `Components/BoardHeader`, `Client/State`, CSS

**Task 9: Add a card** (S) · depends on: 7
- [x] A title adds a card at the bottom of the list; empty or too long is refused on the server
- Verify: integration tests; browser. Files: `Features/Cards`, `Components/AddCardForm`

**Task 10: Drag cards** (M) · depends on: 8, 9
- [x] Drag within and between lists, including empty ones, with a dashed placeholder; order survives reload
- [x] A move with an out-of-date version writes nothing and offers **Reload**
- Verify: unit tests for ordering and drop position, integration tests for refusal; scripted drags.
  Files: `Features/Cards/MoveCard`, `Domain`, `Client/State`, `Pages/Board`

**Checkpoint B:** sign in as Alice, see the seeded board, add and drag cards, restart, and find them there.

### Phase 3: Lists and card dialog

**Task 11: Add and rename lists** (M) · depends on: 7
- [x] *Add a list* appends one; rename from the ⋯ menu; names are 1–100 characters
- Verify: integration tests; browser. Files: `Features/Lists`, `Components/ListMenu`, `Components/AddListForm`

**Task 12: Reorder and remove lists** (M) · depends on: 11
- [x] *Move left* and *Move right* persist the order
- [x] A list with cards is not removed (message); a card arriving at the same moment is not lost
- Verify: integration tests, including the concurrent case. Files: `Features/Lists`, `Domain`, `ListMenu`

**Task 13: Card dialog: title, description, list, due date** (M) · depends on: 10
- [x] Opens with the latest card; **Save** applies, Cancel and Escape discard
- [x] Changing List puts the card at the bottom of that list
- [x] A stale save is refused; the user's edits stay on screen until **Reload**
- Verify: integration tests for two sessions; browser. Files: `Features/Cards`, `Components/CardDialog`

**Task 14: Checklist** (M) · depends on: 13
- [x] Add, tick, rename and remove items, with the progress bar; all applied on Save
- Verify: unit and integration tests; browser. Files: `Components/ChecklistEditor`, `Features/Cards`

**Task 15: Labels** (M) · depends on: 13
- [x] Popover ticks labels (applied on Save), and creates or renames them (applied at once)
- [x] Names are unique per board ignoring case; five colours; order of adding is kept
- Verify: unit and integration tests; browser. Files: `Features/Labels`, `Components/LabelPopover`

**Task 16: Assignees** (S) · depends on: 13
- [x] Only board members can be assigned; order of adding is kept
- [x] At 1440×700 the dialog matches `card.png`
- Verify: integration tests; screenshot comparison. Files: `Components/AssigneePicker`, `Features/Cards`

**Checkpoint C:** the dialog does everything in requirement 9 except removing, and matches `card.png`.

### Phase 4: Archive, filter, members

**Task 17: Archive and restore** (M) · depends on: 12, 13 · **high risk: removal (reversible)**
- [x] *Remove card* archives at once; **Archived cards** lists title, labels, former list and date
- [x] **Restore** returns all content to the former list, else the first; with no lists, a message
- Verify: unit tests for the target rule, integration tests. Files: `Features/Cards`, `Components/ArchivedCards`

**Task 18: Filter** (S) · depends on: 8, 10
- [x] Text matches title or description ignoring case; labels match any; both must match; not saved
- Verify: unit tests; browser, including a drag while filtered. Files: `Client/State/CardFilter`, `BoardHeader`

**Task 19: Members** (M) · depends on: 16 · **high risk: permissions**
- [x] Lists name, email and role; the Owner adds by email, with messages for unknown or existing
- [x] Removing a member also unassigns them; the Owner cannot be removed; a Member gets 403
- Verify: integration tests. Files: `Features/Members`, `Components/MembersDialog`

**Task 20: Delete board and lost access** (M) · depends on: 19 · **high risk: deletion (data kept)**
- [x] The Owner deletes after confirming; the board disappears but stays in the database
- [x] Acting on a deleted board, removed list or lost membership says it is no longer available
- Verify: integration tests. Files: `Features/Boards`, `MembersDialog`, `Client/Services`

**Checkpoint D:** a fresh-context security review of tasks 7, 19 and 20 has no open findings.

### Phase 5: Acceptance

**Task 21: Check the success criteria** (M) · depends on: all
- [x] Each of criteria 1–11 is checked and its result recorded, including a fresh clone and a full restart
- [x] Every row of the `data-testid` table is verified in the running app
- Verify: full test run, scripted walk-through, reference screenshots. Files: fixes only

## Risks and mitigations

| Risk | Impact | Mitigation |
|---|---|---|
| Aspire 17 wants a development certificate or other setup | High | Proven first, in Task 1 |
| The automated check drags differently from my scripts | Medium | Try one-step and stepped drags; drop on cards and empty space |
| Blazor's inline import map is blocked by the script policy | Medium | Allow it by hash; load the app in Task 4 |
| Fluent components style or behave unlike the references | Medium | Compare screenshots in tasks 8 and 16; report any departure from the Fluent rule |
| Container images or packages unavailable | Low | Postgres images and NuGet access already confirmed |

## Open questions

None beyond the decisions above. The spec's four open questions use their defaults.

## Results (Task 21)

Checked on commit 5c60e2f. "Fresh clone" means a new clone with an empty package cache, an empty home
directory and no database volume; the `postgres:18.6` image was already on the machine.

| # | Success criterion | Result | How it was checked |
|---|---|---|---|
| 1 | `dotnet run` alone serves `:5080` | Pass | Fresh clone, up in 34 s |
| 2 | Exact seed data, not added again | Pass | Integration tests; restart of the fresh clone |
| 3 | Every `data-testid`; none on archived entries | Pass | Browser walk-through of the whole table |
| 4 | Requirements work as written | Pass | Tests and browser flows |
| 5 | Changes survive reload and stop/start | Pass | Fresh clone, reload and full restart |
| 6 | 401 when signed out; old cookie refused | Pass | Integration tests; live 401 check |
| 7 | 404 for a non-member, 403 for a Member | Pass | Tests calling every endpoint with real ids |
| 8 | Second of two saves refused | Pass | Integration test; two browser sessions |
| 9 | Archive and restore; list with cards stays | Pass | Integration tests; browser |
| 10 | Matches the references at 1440×700 | Pass | Screenshots compared by eye; only *Archived cards* is added |
| 11 | No warnings, tests and format pass | Pass | Fresh clone: 97 unit and 109 integration tests |

### Changes from the plan

- The board row is locked instead of the list row (Task 9).
- The AppHost uses `Microsoft.NET.Sdk` with `Aspire.Hosting.AppHost` and `Aspire.Hosting.Dotnet`, because
  Aspire 17 deprecates the AppHost SDK and its way of adding a project.
- `YamlDotNet` is pinned to 18.1.2: the version Aspire brings in has a high-severity advisory.
- xUnit v3 3.2.2, not 4: with 4, `dotnet test TaskBoard.slnx` does not work as the spec writes it.

### Accepted limits

- Behind the local Aspire proxy all clients share one address, so also one sign-in rate limit.
- A tab left open shows the earlier user's name after another tab signs in as someone else. Access is
  still checked against the signed-in user.
- If the card a drag is aimed at has just been moved away, the dragged card goes to the end of that list.
- A board owner can learn whether an email address has an account, from the messages the spec asks for.

### Departures from the Fluent component rule

- The *Reload* link in the crash banner (`wwwroot/index.html`) is plain HTML: it shows when the app has
  stopped, so no component can render.
