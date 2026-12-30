# 07: Checklists

**What to build:** A Member breaks a Card into Checklist items and ticks them off, and the Board shows progress.

**Blocked by:** 04

**Status:** resolved

Spec: `../spec.md`. The `data-testid` attributes and seed data are defined in `TASK.md`.

- [ ] Items can be added, ticked, renamed and removed in the dialog, applied on Save and covered by the conflict check
- [ ] The dialog shows a progress bar and count; Cards show "n of m", marked when all are done
- [ ] A Card without items shows no progress
- [ ] The seed has the progress counts from `TASK.md`

## Comments

Implemented on branch `task-board` (4a06f9d); review fixes in a591e64.
