# Task list: Task Board V1

Plan: `tasks/plan.md`. Spec: `SPEC.md`. Test ids and seed data: `TASK.md`.

Common to every task: `dotnet build TaskBoard.slnx -warnaserror`, `dotnet test TaskBoard.slnx` and
`dotnet format TaskBoard.slnx --verify-no-changes` pass, then one commit.

## Phase 1: Foundation and risks

- [x] **Task 1: Walking skeleton on port 5080** (depends: none; large by nature, it is scaffolding)
  - Accept: `dotnet run --project src/TaskBoard.AppHost` starts PostgreSQL (data volume, kept password) and
    serves a Blazor WebAssembly page with Fluent UI on `http://localhost:5080`, plain HTTP, `Development`.
  - Accept: the same works from a clean copy with an empty `HOME` and NuGet cache.
  - Verify: one integration test gets the page through `Aspire.Hosting.Testing`, without the data volume.
  - Files: `TaskBoard.slnx`, `src/*/*.csproj`, `AppHost.cs`, `Program.cs`, `tests/`, `.editorconfig`

- [x] **Task 2: UI component trial** (depends: 1)
  - Accept: `FluentSortableList` or `FluentDragContainer` is chosen for showing a placeholder and a tilted card
    across lists.
  - Accept: known for `FluentCard` (keyboard), text inputs, `FluentSelect` and `FluentDatePicker`: where
    `data-testid` lands and whether the element can be typed into or picked.
  - Verify: browser check; decision recorded in `tasks/ui-trial.md`. No automated test.

- [x] **Task 3: Sign-in and protection** (depends: 1; authentication)
  - Accept: a seeded user signs in and out; every other page redirects to sign-in; other API calls get 401.
  - Accept: five failed attempts lock the account for five minutes; writes without the CSRF header are refused.
  - Verify: integration tests for each of the above; browser check of the `login-*` and `logout` ids.
  - Files: `Data/`, first migration, `Features/Auth/`, client login page and layout

### Checkpoint A: clean-machine start, sign-in works, drag component chosen

## Phase 2: Reading the board

- [x] **Task 4: Board schema, seed and access rule** (depends: 3; permissions)
  - Accept: empty development database is seeded exactly as in `TASK.md`, only once, only in `Development`.
  - Accept: members see the board through the API, others get 404.
  - Verify: unit tests for the access rule; integration tests compare the API output with the seed table.
  - Files: `Data/` entities, migration, `Data/Seed`, `Features/Boards/`
  - Then: fresh-context security review of tasks 3 and 4.

- [x] **Task 5: Board overview and new board** (depends: 4)
  - Accept: one tile per board; creating one (name 1–100) adds a tile, stays on the overview, has five labels
    and no lists; the creator is owner.
  - Verify: integration test for create and name limits; browser check of `board-*` ids, keyboard open.
  - Files: `Features/Boards/`, `Pages/Boards.razor`, `Contracts/`

- [x] **Task 6: Board page, read only** (depends: 2, 4)
  - Accept: header, member avatars, lists with counts and card fronts match `reference/board.png`.
  - Accept: due date as `30 Dec`, overdue with icon, red and the word; `3 of 5` green when complete and hidden
    without items; initials with full name on hover and to screen readers.
  - Verify: unit tests for overdue, progress and initials; screenshot at 1440×700 against the reference.
  - Files: `Contracts/Rules/`, `Pages/Board.razor`, `Components/CardFront.razor`, CSS

### Checkpoint B: each seeded user sees exactly what the seed table says

## Phase 3: Editing

- [x] **Task 7: List actions** (depends: 6)
  - Accept: add (goes last), rename, Move left, Move right, Remove list; name 1–100.
  - Accept: a list with non-archived cards cannot be removed, also by direct API call.
  - Verify: unit tests for ordering and removal rule; integration test; `list*` ids.

- [x] **Task 8: Add card, card dialog core, version conflicts** (depends: 6)
  - Accept: a new card goes last; dialog edits title, description, list and due date with Save, Cancel, Esc.
  - Accept: a card opens with Enter or Space, and changing **List** moves it last there.
  - Accept: a save from an old version changes nothing, tells the user, offers Reload and keeps the typed text.
  - Verify: unit tests for limits and versions; integration test for the 409; `card*` ids.

- [x] **Task 9: Checklist** (depends: 8)
  - Accept: items are added, ticked, renamed and removed (1–200), held until Save; progress bar updates.
  - Verify: unit tests for applying item changes; integration round trip.

- [x] **Task 10: Labels and assignees** (depends: 8)
  - Accept: labels are picked on the card; add and rename save at once; five colours; unique ignoring case.
  - Accept: only board members can be assigned, also by direct API call.
  - Verify: unit tests for label rules; integration test for a non-member assignee.

- [x] **Task 11: Drag and drop** (depends: 2, 8)
  - Accept: mouse drag within and between lists, with placeholder and tilted card; order survives a reload.
  - Accept: a drag from an old version changes nothing and offers Reload.
  - Verify: unit tests for move ordering; integration test; real mouse events in the browser.

- [x] **Task 12: Filter** (depends: 6)
  - Accept: text matches title or description ignoring case; any selected label; both combine.
  - Accept: hidden cards are not rendered, counts show visible cards, selection marked by more than colour,
    not saved.
  - Verify: unit tests for the filter rule; browser check of `filter-text`.

### Checkpoint C: keyboard only: sign in, open a card, move it, save

## Phase 4: Members, removal and handover

- [x] **Task 13: Members** (depends: 10; permissions)
  - Accept: **Members** shows roles; the owner adds by email (message for unknown or existing) and removes.
  - Accept: removal clears that person's assignments on the board; the owner cannot be removed.
  - Verify: integration test of every row of the access table by direct API call.
  - Then: fresh-context security review of access.

- [x] **Task 14: Archive and restore** (depends: 8; soft delete)
  - Accept: **Remove card** archives at once; **Archived cards** shows title, labels, former list, **Restore**.
  - Accept: restore keeps all fields, goes last in the former list, else last in the first list and says which,
    else asks for a list. Old versions are refused.
  - Verify: unit tests for the restore target; integration tests; `card-dialog-remove`.

- [x] **Task 15: Delete board** (depends: 5, 6; soft delete, permissions)
  - Accept: owner only, asks for confirmation, returns to the overview, gone for everyone, rows kept.
  - Verify: integration test: member gets 403, then 404 for all after the owner deletes.

- [x] **Task 16: Layout, accessibility and handover check** (depends: all)
  - Accept: success criteria 1–13 of the spec each have a test or a recorded manual check.
  - Verify: every `TASK.md` test id; 1024 and 1440 px; keyboard and contrast; data after restart; clean-machine
    start again; `README.md` with run and test commands; deviations listed.

### Checkpoint D: all success criteria met, work committed on `main`, nothing pushed
