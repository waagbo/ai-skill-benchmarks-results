# Implementation Plan: Task board — V1

Source spec: SPEC.md

## Overview

Build the task board in `SPEC.md` as vertical slices. Each task goes from database to screen, leaves
the solution building and running, and ends in one commit. The riskiest pieces come first: the Aspire
start-up with a persistent database, Fluent UI 5.1 web components carrying the `data-testid`
attributes, and drag and drop.

## Architecture decisions

- **One origin.** `TaskBoard.Web` serves the API under `/api` and the published Blazor WebAssembly
  client. Static files are public and hold no data; every `/api` endpoint except login requires a user.
- **401/403/404, never redirects, from the API.** The client handles the redirect to sign-in.
- **One membership check** shared by all board endpoints. A missing board, a deleted board and a board
  you are not a member of all answer 404.
- **Order is an integer position**, renumbered inside a transaction that first locks the board row.
  Adding, moving, restoring and removing lists all take that lock, so two requests cannot produce
  duplicate positions or slip a card into a list that is being removed.
- **Card `Version` is the concurrency token.** Save, move, archive, restore and unassignment through
  member removal increase it. Renumbering neighbouring cards and renaming a label do not.
- **The client sends card moves one at a time**, each with the version returned by the previous one, so
  quick keyboard moves do not conflict with each other.
- **Pure rules live in `TaskBoard.Shared`** (ordering, filter, overdue, input limits, restore target)
  and are unit tested without Docker.
- **Drag and drop uses `FluentDragContainer`/`FluentDropZone`**, the library's own components. The plan
  first chose `FluentSortableList`; in task 8 it turned out to download SortableJS from `unpkg.com` at
  run time, so the fallback was taken.

## Decisions the spec does not cover (approving the plan approves these)

| Topic | Proposal |
|---|---|
| Input limits (characters) | Board and list name 100, label name 50, card title 200, description 10,000, checklist item 200. At most 100 checklist items per card. Text is trimmed; names, titles and items must not be blank |
| Duplicate names | Boards and lists may share a name. Label names stay unique, as the spec says |
| Order shown | Board tiles and labels by creation. Labels and assignees on a card in the order they were added, which matches the screenshot ("Development, Content") |
| Moving while filtered | The card lands next to the visible card it was dropped on or stepped past. Hidden cards keep their relative order |
| Supporting packages | Treated as covered by spec section 2: `Microsoft.AspNetCore.Components.WebAssembly` and `.Server`, `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Aspire.Hosting.PostgreSQL`, `Aspire.Npgsql.EntityFrameworkCore.PostgreSQL`, `Microsoft.EntityFrameworkCore.Design`, `dotnet-ef`, `Testcontainers.PostgreSql`, `Microsoft.NET.Test.Sdk`, the xUnit runner, and the OpenTelemetry packages from the Aspire service-defaults template. Anything else is asked about first |
| Git | Commits go directly on `main`, the branch checked out at the start (product owner's instruction at approval). Nothing is pushed |

## Tasks

Status is tracked in `tasks/todo.md`. Commands: `dotnet build TaskBoard.slnx -warnaserror`,
`dotnet test TaskBoard.slnx`, `dotnet format TaskBoard.slnx --verify-no-changes`. Every task must pass
all three before its commit. "Chrome" means a manual check of the running app, driven by throwaway
scripts kept outside the repository (spec section 7).

### Phase 1: Foundation

**Task 1: Walking skeleton** — depends on: none
- The solution of spec section 5 builds with warnings as errors.
- `dotnet run --project src/TaskBoard.AppHost` starts PostgreSQL (volume `taskboard-postgres-data`) and
  the web app on `http://localhost:5080`, with no certificate or other setup step.
- A Fluent UI component renders in the WebAssembly client.
- Verify: one unit and one integration smoke test pass; page loads in Chrome without console errors.
- Files: solution, `src/*/`, `tests/*/`, build settings, `.editorconfig`

**Task 2: Data model, migrations, seed** — depends on: 1
- Migrations apply at start-up. An empty database in `Development` gets the data in `TASK.md` and
  spec "Seed data"; a second start adds nothing; other environments get no users.
- Verify: integration tests for migrate and seed on an empty database; restart the AppHost and check the
  database is still readable (volume and password survive).
- Files: `Web/Data/*`, `Web/Migrations/*`, seed, tests

**Task 3: Sign-in and sign-out** *(auth)* — depends on: 2
- API calls without a session answer 401; 10 failed attempts lock the account for 5 minutes; the cookie
  is HTTP-only and SameSite.
- Signed out, every client route leads to sign-in; signed in, the header matches the design.
- `login-email`, `login-password`, `login-submit`, `logout` work.
- Verify: integration tests for refusal, login, logout, lockout; Chrome.
- Files: `Web/Auth/*`, `Client/Auth/*`, layout, contracts, tests

**Checkpoint A:** sign in as Alice in Chrome; confirm a script can fill the Fluent inputs through
their test ids.

### Phase 2: Boards and reading

**Task 4: Overview and new board** — depends on: 3
- Users see tiles only for their boards; Carol sees none.
- A new board has its creator as owner, five labels and no lists.
- `board-tile`, `board-create`, `board-name-input`, `board-create-submit` work.
- Verify: integration tests for access and creation; Chrome.

**Task 5: Read the board** — depends on: 4
- Lists, counts and cards with labels, due date, overdue, progress and avatars, as in
  `reference/board.png`. `board-title`, `list`, `data-list-name`, `card`, `data-card-title` are present.
- Non-members get 404.
- Verify: unit tests for overdue and date text; integration tests for 404; screenshot comparison at
  1440×700.

### Phase 3: Cards

**Task 6: Add a card** — depends on: 5
- A card is added at the end of any list; blank and over-long titles are refused.
- `card-add`, `card-title-input`, `card-add-submit` work.
- Verify: unit tests for limits and append; integration test for add and membership; Chrome.

**Task 7: Move by keyboard** — depends on: 6
- Shift+arrows move the focused card within its list and to neighbouring lists; the move is announced
  and focus stays on the card. A stale version writes nothing and says why.
- Verify: unit tests for move rules; integration tests for move, stale move, unchanged neighbour
  versions; Chrome, including several quick key presses.

**Task 8: Move by drag** — depends on: 7
- Cards drag within and between lists, with the placeholder of `board-annotated.png`; the order survives
  reload. A failed save restores the server's state and says why.
- Verify: unit test for mapping a drop index to a move; Chrome drags, then reload and restart.

**Task 9: Card dialog: title, description, list, due date** — depends on: 6
- Opening a card (click, Enter or Space) shows `card-dialog` as in `reference/card.png`. Save applies
  everything together; Cancel and Escape discard.
- `card-dialog-title`, `-description`, `-list`, `-save` work.
- A stale save writes nothing, keeps the typed text and offers a reload.
- Verify: integration tests for save, list change and stale save; Chrome with two sessions.

**Task 10: Checklist** — depends on: 9
- Items can be added, ticked, reworded and removed; progress shows in the dialog and on the tile.
- Verify: unit tests for limits; integration test for save; Chrome.

**Task 11: Labels** — depends on: 9
- Labels are put on a card on Save. Adding and renaming apply at once and do not count as a card change.
- Names are unique per board ignoring case; only the five colours are accepted.
- Verify: integration tests for uniqueness, colours, foreign board's label; Chrome.

**Task 12: Assignees** — depends on: 9
- Only board members can be assigned.
- Verify: integration test rejecting a non-member; Chrome.

**Checkpoint B:** all card features work in Chrome; dialog compared with `reference/card.png`.

### Phase 4: Lists, filter, members

**Task 13: Lists** — depends on: 8
- Add, rename, "Move left", "Move right", "Remove" from the "…" menu. `list-add`, `list-name-input`,
  `list-add-submit` work.
- The server refuses to remove a list with cards on the board; archived cards do not count; a removed
  list is hidden, not deleted.
- Verify: unit tests for reorder; integration tests for removal rules; Chrome.

**Task 14: Filter** — depends on: 8, 11
- Text (title or description, ignoring case) and labels (any of the selected) must both match; counts
  show visible cards; `filter-text` works. Moving while filtered follows the decision above.
- Verify: unit tests for filter and filtered moves; Chrome.

**Task 15: Members** *(permissions)* — depends on: 12
- "Members" lists people and roles. Only the owner adds (by email) or removes; unknown and duplicate
  addresses give clear messages; the owner cannot be removed.
- Removal unassigns the person from all of the board's cards, archived ones included.
- Verify: integration tests for every role against add and remove, and for unassignment; Chrome.

### Phase 5: Archive and deletion

**Task 16: Archive and restore** — depends on: 13, 14, 15
- `card-dialog-remove` archives at once. "Archived cards" lists them newest first with **Restore**, as
  described in spec section "Archive", including a removed list and a board with no lists.
- A stale archive, or saving an archived card, writes nothing and says why.
- Verify: unit tests for the restore target; integration tests for archive, restore, stale cases; Chrome.

**Task 17: Delete board** *(permissions, deletion)* — depends on: 16
- Owner only, after confirmation. The board and everything on it then answers 404; rows stay in the
  database.
- Verify: integration tests for roles and for every board endpoint after deletion; Chrome.

### Phase 6: Verification

**Task 18: Look and accessibility** — depends on: 17
- Board and dialog match the screenshots at the same window size; screens without one use the same style.
- Keyboard operation, accessible names, contrast of at least 4.5:1, horizontal scrolling when narrow.
- Verify: screenshots and a contrast and accessible-name check in Chrome.

**Task 19: Success criteria and review** — depends on: 18
- All 15 criteria in spec section 9 checked one by one, from a clean clone and an empty volume, and
  after a restart.
- A fresh-context security review of the auth, membership and deletion code; findings fixed or reported.
- Spec updated with the decisions above and its status. Fluent UI deviations listed.

## Risks and mitigations

| Risk | Impact | Mitigation |
|---|---|---|
| Fluent UI 5 inputs or dropdown do not expose test ids to an automated check | High | Verify through the DOM at Checkpoint A and again in task 9 |
| `FluentSortableList` moves DOM nodes behind Blazor's back, or does not fit the filter | High | Task 8 comes early; fall back to the drop-zone components |
| Database password changes between runs, locking out the volume | High | Persisted Aspire parameter; restart check in task 2 |
| `dotnet run` needs a trusted development certificate | High | HTTP launch profile; checked in task 1 |
| Card versions conflict falsely | Medium | Rules above, with integration tests in task 7 |

## Open questions

None beyond the proposals above. Spec items marked **(A)** apply as written.
