# 07: Checklists

**What to build:** In the card dialog, a member adds, ticks, renames and removes checklist items, and sees progress.

**Blocked by:** 06 (Add and edit cards)

**Status:** resolved

**Spec:** `../spec.md`

- [ ] The dialog shows the items with checkboxes, a progress bar and the count, as in the reference
- [ ] Items can be added, ticked, unticked, renamed and removed. Item text cannot be empty
- [ ] Item changes wait for **Save**, and **Cancel** discards them
- [ ] The progress on the card on the board updates after saving
- [ ] A removed item is marked, not physically deleted, and is never shown
- [ ] A checklist change by someone else makes an older save be refused
- [ ] Integration tests cover item changes and the conflict

## Answer

Built in `ee0b392` (merged at `7568ed7`). That a removed item is kept has no test, because the API cannot show it. Later review fixes: `9a8b00d`, `194b752`. Integrated on branch `task-board`.
