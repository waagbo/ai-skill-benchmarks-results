# 10: Checklists

Spec: `.scratch/task-board/spec.md`

**What to build:** A Member breaks a Card into Checklist items and ticks them off. Progress shows in the dialog and on the Card. Seeding only fills an empty database, so reset the local database to see new seed data.

**Blocked by:** 04 (Cards and the Card dialog)

**Status:** resolved

- [ ] Items can be added, ticked, unticked, renamed and removed. Changes wait for Save.
- [ ] A removed item is really removed.
- [ ] An item's text can't be empty or longer than 200 characters.
- [ ] The dialog shows "3 of 5" with a progress bar, as in `reference/card.png`.
- [ ] A Card shows "3 of 5", looking different when all are ticked, and nothing when it has no items.
- [ ] Seeded counts match `TASK.md`. *Design the pricing page* has the item texts from `reference/card.png`.
- [ ] Unit tests cover progress. API tests cover adding, ticking, renaming and removing.

## Answer

Implemented on branch `task-board`, commit 380fd1e.
