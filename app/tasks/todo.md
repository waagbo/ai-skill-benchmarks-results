# Tasks: Task board V1

Every task also needs: build without warnings, all tests and the format check passing, one commit.

## Phase 1: Foundation

- [x] **1. Skeleton.** Solution, the six projects from the spec, `.editorconfig`, warnings as errors.
  - Accept: `dotnet run --project src/TaskBoard.AppHost` serves a Fluent UI page on :5080 with PostgreSQL running; both test projects run.
  - Depends: none
- [x] **2. Spike: drag and drop, test ids.** Throwaway page, not committed.
  - Accept: a card can be dropped at a chosen position within and between lists; each kind of control in the contract carries its `data-testid`. Findings and any deviation recorded in `SPEC.md`.
  - Depends: 1
- [x] **3. Sign-in and sign-out.** Identity, cookie, lockout, first migration, seeded users, login page, redirect.
  - Accept: seeded users sign in and out; wrong email and wrong password give the same message; API calls without a cookie get 401.
  - Depends: 1
- [x] **4. Board data, seed and overview.** Entities, migration, `BoardAccess`, role rules, seed, tiles, create board.
  - Accept: seed matches `TASK.md` and a second start adds nothing; Alice and Bob see the board, Carol none; a new board has five labels and no lists.
  - Depends: 3
- [x] **5. Board view.** Read the board: header, lists, counts, cards with labels, due badge, progress, assignees.
  - Accept: looks like `reference/board.png`; overdue and date format tested; a non-member gets 404 from API and URL.
  - Depends: 2, 4

### Checkpoint: the seeded board is visible, integration test covers migrate, seed, sign-in and refusal

## Phase 2: Changing things

- [x] **6. Lists.** Add, rename, move left and right, remove when empty; delete board (owner).
  - Accept: a list with cards cannot be removed in UI or API; only the owner can delete a board.
  - Depends: 5
- [x] **7. Add cards and move them.** Add at bottom, drag and drop, card menu; introduces the card version.
  - Accept: moves by mouse and by keyboard survive a reload; a move from an outdated version gets 409.
  - Depends: 2, 6
- [x] **8. Card dialog: basics.** Title, description, list, due date, Save, Cancel, Escape.
  - Accept: changes persist only on Save; empty title and over-limit text are rejected by the server.
  - Depends: 7
- [x] **9. Card dialog: checklist.** Add, tick, rename, remove, progress bar.
  - Accept: progress is right on dialog and card; removed items stay in the database.
  - Depends: 8
- [x] **10. Card dialog: labels and assignees.** Picker, add and rename labels, assign members.
  - Accept: label names unique per board ignoring case; only board members can be assigned.
  - Depends: 8
- [x] **11. Archive and restore.** Remove card, archived cards view.
  - Accept: restore brings back all fields to the bottom of its list, or of a chosen list if that one is removed.
  - Depends: 9, 10
- [x] **12. Filter.** Text and label buttons.
  - Accept: OR between labels, AND with text; pressed state exposed; counts show visible cards.
  - Depends: 5, 10
- [x] **13. Members.** View; owner adds by email and removes.
  - Accept: a removed member loses assignments and gets 404 on the next request; unknown or existing address gives a clear message.
  - Depends: 10

### Checkpoint: all eleven features work

## Phase 3: Finish

- [x] **14. Conflicts and permissions.** Reload offer in board and dialog; test of the whole roles table against the API.
  - Accept: the second of two saves is rejected and the unsaved input stays visible; every role row has a test.
  - Depends: 11, 13
- [x] **15. Design and accessibility pass.** Compare with `reference/`, keyboard only, focus, contrast, announced errors, narrow window.
  - Accept: success criteria 5 and 10 checked in Chrome; findings fixed.
  - Depends: 14
- [x] **16. Final check.** README, clean start on an empty volume, restart keeps data, spec status.
  - Accept: success criteria 1 to 11 each checked and reported.
  - Depends: 15
