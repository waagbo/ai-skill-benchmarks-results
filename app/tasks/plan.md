# Implementation Plan: Task Board V1

Source spec: SPEC.md

## Overview
A Trello-style board: .NET 10, Aspire 17, ASP.NET Core minimal APIs hosting a Blazor WebAssembly client with Fluent UI 5.1.0, PostgreSQL through EF Core 10. Built as vertical slices, one commit per task. Task list: `tasks/todo.md`.

## Architecture Decisions

**Versions** (checked on nuget.org, 2026-12-30): Aspire 17.0.2, Fluent UI components and icons 5.1.0, EF Core / Identity 10.0.x (11.x exists but targets .NET 11), Npgsql EF 10.0.x, xUnit v3 on Microsoft.Testing.Platform (`global.json` selects the runner).

**Packages the spec implies but does not name.** Approving this plan approves them: `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Design` (and the `dotnet-ef` local tool), `Microsoft.AspNetCore.Components.WebAssembly` and `.Server`, and the packages of the standard Aspire ServiceDefaults template (OpenTelemetry, service discovery, HTTP resilience). The Aspire Npgsql client integration is not used; the web app reads the connection string Aspire injects.

**Data model.** `User` (Identity + display name), `Board` (DeletedAt), `Membership` (role), `List` (Position, RemovedAt), `Card` (ListId, Position, DueDate as `DateOnly`, Version, ArchivedAt), `ChecklistItem`, `Label`, `CardLabel`, `Assignment`. Lists, cards and boards are only ever marked, never deleted.

**Permissions.** One `BoardAccess` service is the only way endpoints load boards and their contents. It returns null for non-members and deleted boards, which becomes 404.

**Sign-in.** ASP.NET Core Identity in our database, hardened as listed in the spec: lockout, per-address limit on failed attempts, server-side sessions (`ITicketStore` in PostgreSQL), strict cookie, CSRF header and origin check, security headers. The API returns 401 without redirects. A fallback authorization policy protects every endpoint; sign-in and static files opt out. No second factor: it was not asked for and the seeded accounts must sign in with a password alone.

**Concurrency.** Writes that place cards or change lists run in a transaction that first locks the board row, so "list is empty" and "card is still where you saw it" are checked at the moment of writing. `Card.Version` (a concurrency token) rises on content, label, assignee, checklist, archive and list changes, not on reordering within a list.

**Moving.** A move request is `(cardId, expectedListId, targetListId, beforeCardId?)`. A neighbour card instead of an index keeps the drop position right while the filter hides cards.

**Dragging.** `FluentDragContainer`. `FluentSortableList` was tried first and dropped: it loads SortableJS from `unpkg.com`, which the Content-Security-Policy blocks.

**Tests.** Rules are pure functions and written test-first. Integration tests start the AppHost through `Aspire.Hosting.Testing` with the persistent volume switched off and a random port, so they never touch development data.

**UI checks.** The spec excludes automated browser tests from the project. To check my own UI work I drive a headless browser from a scratch directory outside the repo (installing Playwright there if none is present). Nothing from it is committed.

## Dependency order
1 → 2 → 3 → 4. Then 4 → 5 → 6 (drag risk early), 4 → 7 → 8, 7 → 9 → 10, 11 → 12, {8, 10, 11} → 13, 11 → 14 → 15, 4 → 16, all → 17 → 18.

## Task List

### Phase: Foundation

#### Task 1: Solution skeleton that starts
**Acceptance criteria:**
- `dotnet run --project src/TaskBoard.AppHost` starts PostgreSQL (persistent volume) and the web app on http://localhost:5080, showing a Blazor page with the Fluent providers
- Projects match the spec structure; `.editorconfig`, nullable, warnings as errors, `global.json`; test projects run
- Build and format check are clean; spec Commands section matches reality

**Verification:** build, test, format; request :5080
**Dependencies:** None
**Files:** solution, `src/*`, `tests/*`, `SPEC.md`
**Scope:** Large (scaffolding)

#### Task 2: Sign in and out
**Acceptance criteria:**
- Lockout, per-address failure limit, server-side revocable sessions, cookie flags, CSRF checks and security headers work as the spec lists
- Migration and Development seeder create the three users; sign-in, sign-out and current-user work with the cookie
- Without a session every page goes to sign-in and every other API call returns 401; wrong email and wrong password give the same error
- Sign-in page and header carry `login-email`, `login-password`, `login-submit`, `logout`

**Verification:** integration tests for 401, same error, sign-out; sign-in in the browser
**Dependencies:** 1
**Files:** `Features/Auth`, `Data/`, `Client/Pages`, integration fixture
**Scope:** Medium

#### Task 3: Board overview and creating boards
**Acceptance criteria:**
- Users see only boards they own or belong to; `board-tile`, `board-create`, `board-name-input`, `board-create-submit` work
- Creating a board needs a name, makes the creator owner and adds the five labels
- `BoardAccess` gives non-members 404

**Verification:** unit tests for name validation and permissions; integration test for non-member 404
**Dependencies:** 2
**Files:** `Features/Boards`, `Data/`, `Client/Pages`
**Scope:** Medium

### Phase: Core board

#### Task 4: Board view with seed data
**Acceptance criteria:**
- Seeder creates exactly the `TASK.md` board, lists, cards, labels, relative dates, checklist counts and assignees
- Board looks like `board.png`: header, avatars, list counts, labels, due and overdue badge, progress, initials with accessible names
- `board-title`, `list` / `data-list-name`, `card` / `data-card-title`

**Verification:** unit tests for overdue, date format, initials; screenshot comparison
**Dependencies:** 3
**Files:** seeder, `Features/Boards`, `Client/Pages`, `Client/Components`
**Scope:** Large

#### Task 5: Drag cards within and between lists
**Acceptance criteria:**
- Drag works within a list, across lists and into an empty list, with a placeholder, and survives reload
- Moving a card that was meanwhile moved to another list or archived is rejected with a message and the board refreshes

**Verification:** unit tests for ordering and move rules; integration test for a stale move; drag in the browser
**Dependencies:** 4
**Files:** `Features/Cards`, `Client/Components`
**Scope:** Medium

#### Task 6: Move cards by keyboard
**Acceptance criteria:**
- Each card has a "Move" menu (up, down, to list), visible on hover and focus, operable by keyboard
- The result is announced and focus stays on the card

**Verification:** unit tests for up/down targets; keyboard walk-through
**Dependencies:** 5
**Files:** `Client/Components`
**Scope:** Small

#### Task 7: Add cards, add and rename lists
**Acceptance criteria:**
- "Add a card" creates at the bottom; new lists go last; rename works
- Titles and names are validated on the server with length limits; adding to a removed list is rejected and the board refreshes
- `card-add`, `card-title-input`, `card-add-submit`, `list-add`, `list-name-input`, `list-add-submit`

**Verification:** unit tests for validation and positions; browser
**Dependencies:** 4
**Files:** `Features/Lists`, `Features/Cards`, `Client/Components`
**Scope:** Medium

#### Task 8: Reorder and remove lists
**Acceptance criteria:**
- "Move left" / "Move right" in the list menu work by keyboard
- "Remove list" is available only without non-archived cards and says why otherwise; the server checks at removal time; the list stays in the database

**Verification:** unit tests for reorder and removal rule; integration test for removing a non-empty list
**Dependencies:** 7
**Files:** `Features/Lists`, `Client/Components`
**Scope:** Small

### Phase: Card dialog

#### Task 9: Dialog with title, description, list, due date, save and cancel
**Acceptance criteria:**
- Dialog matches `card.png` layout; Save stores all and closes, Cancel and Escape discard; choosing a list moves the card to its bottom
- A stale Save is refused (409) with a message and an offer to reload the card; saving into a removed list is rejected
- `card-dialog`, `card-dialog-title`, `card-dialog-description`, `card-dialog-list`, `card-dialog-save`

**Verification:** unit tests for conflict detection and validation; integration test for a stale save
**Dependencies:** 7
**Files:** `Features/Cards`, `Client/Components`
**Scope:** Medium

#### Task 10: Checklist
**Acceptance criteria:**
- Items can be added, ticked, edited and removed, stored on Save; progress bar and card count follow
- Seeded pricing-page description and items match `card.png`

**Verification:** unit tests for checklist merge and progress; browser
**Dependencies:** 9
**Files:** dialog, `Features/Cards`
**Scope:** Small

#### Task 11: Assign labels and members to a card
**Acceptance criteria:**
- Labels and assignees can be added and removed, stored on Save
- Only board members can be assigned and only the board's labels used (server check)

**Verification:** unit tests for the rules; integration test rejecting a non-member assignee
**Dependencies:** 9
**Files:** dialog, `Features/Cards`
**Scope:** Small

#### Task 12: Add and rename labels
**Acceptance criteria:**
- From "Add a label", effective immediately; name unique on the board ignoring case; five colours only
- Cancel does not undo them

**Verification:** unit tests for label validation; browser
**Dependencies:** 11
**Files:** `Features/Labels`, dialog
**Scope:** Small

#### Task 13: Archive and restore cards
**Acceptance criteria:**
- "Remove card" (`card-dialog-remove`) archives without confirmation; a stale Remove is refused
- "Archived cards" lists newest first with title, labels, list and Restore; restore goes to the bottom, bringing a removed list back last; entries do not use card test ids
- The spec's integration test: a card is saved, archived and restored, and a non-member is refused

**Verification:** unit and integration tests; browser
**Dependencies:** 8, 10, 11
**Files:** `Features/Cards`, `Client/Components`
**Scope:** Medium

### Phase: Sharing and filter

#### Task 14: Members
**Acceptance criteria:**
- Owner adds by email, with clear messages for unknown or existing users; the owner cannot be removed; members can see but not change the member list
- Removing a member removes their assignments on that board and raises those cards' versions

**Verification:** unit tests for role permissions; integration tests for member vs owner
**Dependencies:** 11
**Files:** `Features/Members`, `Client/Components`
**Scope:** Medium

#### Task 15: Delete a board
**Acceptance criteria:**
- Owner only, with confirmation; the board disappears for all, stays in the database, and everything on it returns 404

**Verification:** integration test
**Dependencies:** 14
**Files:** `Features/Boards`, board header
**Scope:** Small

#### Task 16: Filter cards
**Acceptance criteria:**
- Text matches title or description ignoring case; any selected label; text AND labels; not saved
- Pressed state shown by more than colour; `filter-text`; drag and counts stay correct while filtering

**Verification:** unit tests for matching; browser
**Dependencies:** 4
**Files:** `Shared` filter rule, board header
**Scope:** Small

### Phase: Finish

#### Task 17: Accessibility and visual pass
**Acceptance criteria:**
- Keyboard-only walk through every flow, visible focus, labelled inputs, AA contrast
- Board and dialog compared with the references at 1440 px; narrower screens scroll horizontally

**Verification:** axe scan from the scratch directory and a manual walk-through
**Dependencies:** 1-16
**Files:** client styles and components
**Scope:** Medium

#### Task 18: Handover verification
**Acceptance criteria:**
- From a fresh clone and an empty volume, the start command serves the seeded app with no other step
- Data survives an AppHost restart without reseeding; every `data-testid` in `TASK.md` is present
- Build without warnings, all tests and format check pass; README written; Fluent deviations listed

**Verification:** the checks themselves
**Dependencies:** 17
**Files:** `README.md`, fixes
**Scope:** Small

Each phase ends with a self-check (build, tests, format, flows in the running app). In `/build auto` these do not stop the run.

## Risks and Mitigations
| Risk | Impact | Mitigation |
|------|--------|------------|
| Fluent sortable list cannot do empty-list drop or placeholder, or clashes with Blazor re-rendering | High | Task 5 comes early; fallbacks above |
| `dotnet run` on a clean machine needs an HTTPS dev certificate | High | `http` launch profile with unsecured transport allowed |
| Tests reuse the development database or port 5080 | High | Volume and port are configuration, overridden by tests |
| Database password changes between restarts and locks out the volume | High | Aspire password parameter persisted in AppHost user secrets; checked in Task 18 |
| `data-testid` does not reach the element inside a Fluent web component | Medium | Checked in the browser in each UI task |
| Fluent defaults differ from the reference look | Medium | Screenshot comparison in Tasks 4, 9 and 17 |

## Open Questions
None blocking.
