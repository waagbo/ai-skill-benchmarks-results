# 09: Checklists

**What to build:** A Member adds, ticks, renames and removes Checklist items in the card dialog and sees the progress there and on the Card. Part of the task-board spec.

**Blocked by:** 04

**Status:** resolved

- [ ] Items can be added, ticked, unticked, renamed and removed
- [ ] The changes apply on Save and change the Card's version
- [ ] The dialog shows "n of m", a progress bar and ticked items struck through, as in the card screenshot
- [ ] A Card with Checklist items shows "n of m", in green when all are ticked
- [ ] Removed items disappear but are still stored (ADR-0001)
- [ ] The seed matches the counts in `TASK.md`, with the items from the card screenshot on "Design the pricing page" and invented names elsewhere
- [ ] Unit tests cover Checklist progress, and integration tests cover saving items

## Comments

Resolved on branch `task-board`.
