# Tasks: Task board V1

## Phase 1: Foundation

- [x] **1. Solution skeleton that starts** (L, scaffold; depends: none)
  - AC: AppHost starts PostgreSQL with a data volume and the web app on http://localhost:5080, which serves the Blazor app with Fluent UI.
  - AC: Solution has the spec's projects, `.editorconfig`, warnings as errors; stop and restart connects to the same database.
  - Verify: build, format, one integration smoke test against a real PostgreSQL; run the AppHost twice.
- [x] **2. Sign-in and sign-out** (L; depends: 1)
  - AC: Identity tables migrate at startup; Alice, Bob and Carol are seeded in Development only.
  - AC: Data endpoints answer 401 without a session; wrong email and wrong password give the same error; pages lead to sign-in.
  - Verify: integration tests; browser check of `login-*` and `logout`.
- [x] **3. See boards** (L; depends: 2)
  - AC: Board data, migration and the full seed table, seeded once.
  - AC: Overview with `board-tile` and empty state; create board; board page shows lists and cards with labels, dates, overdue, progress, assignees.
  - AC: Carol gets nothing; all board access goes through `BoardAccess`.
  - Verify: tests for seeding, non-member refusal, overdue, date text, initials; browser check.

## Checkpoint A: seed data visible, access refused to non-members

## Phase 2: Cards, lists, movement

- [x] **4. Add lists and cards** (M; depends: 3)
  - AC: `list-add`/`card-add` forms work; new card goes to the bottom; input validated on the server.
  - Verify: ordering and validation tests; browser check.
- [x] **5. Move cards by drag and drop** (M, high risk; depends: 4)
  - AC: Drag within and between lists with a placeholder; order survives reload.
  - AC: A stale card version gets 409 with message and Reload; nothing stored.
  - Verify: ordering and conflict tests; real drag in Chrome.
- [x] **6. Card dialog: title, description, list, position, due date** (M; depends: 5)
  - AC: Nothing stored until Save; Cancel and Escape discard; works by keyboard alone.
  - AC: On conflict the input stays on screen until Reload.
  - Verify: integration test of conflicting save; keyboard check.
- [x] **7. Card dialog: checklist, labels, assignees** (L; depends: 6)
  - AC: Add, tick, rename, remove items; removed items kept in the database.
  - AC: Create and rename labels (stored at once, unique name, five colours); only members assignable.
  - Verify: integration tests; browser check against `card.png`.

## Checkpoint B: a card can be fully edited and moved

- [x] **8. Remove, view and restore cards** (M; depends: 7)
  - AC: `card-dialog-remove` archives at once; archived list newest first; read-only view.
  - AC: Restore goes to the bottom of its list, or a chosen list; stale version refused.
  - Verify: archive/restore tests; browser check.
- [x] **9. Rename, reorder and remove lists** (M; depends: 8)
  - AC: `…` menu with Move left/right, rename, remove; removal refused while the list has cards (archived ones do not count).
  - Verify: list rule tests; keyboard check.
- [x] **10. Filter** (M; depends: 7)
  - AC: Text (title and description) and label toggles with pressed state; counts show visible cards.
  - AC: Dragging while filtered keeps hidden cards' order.
  - Verify: filter tests; browser check.

## Checkpoint C: features 1-7 and 9 work

## Phase 3: Members, board removal, finish

- [x] **11. Members** (M; depends: 8)
  - AC: Owner adds by email and removes; members read-only; owner cannot be removed.
  - AC: Removal unassigns on all cards, archived included, and refuses the next request.
  - Verify: integration tests including Bob calling owner endpoints.
- [x] **12. Delete board** (S; depends: 11)
  - AC: Owner only, confirmation names the board; hidden for everyone, kept in the database.
  - Verify: integration tests.
- [x] **13. Match the reference** (M; depends: 12)
  - AC: Board and dialog visually close to the references at 1440 px; board scrolls when narrow.
  - Verify: screenshots compared side by side.
- [x] **14. Final verification and README** (S; depends: 13)
  - AC: All 11 success criteria checked, including every `data-testid`, restart persistence and a fresh clone.
  - AC: README with run instructions; deviations listed.
  - Verify: full suite; security review of the endpoints.

## Checkpoint D: complete
