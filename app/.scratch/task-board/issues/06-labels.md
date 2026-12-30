# 06: Labels

**What to build:** Cards show their Labels. A Member adds and removes Labels on a Card, and adds and renames the Board's Labels.

**Blocked by:** 04

**Status:** resolved

Spec: `../spec.md`. The `data-testid` attributes and seed data are defined in `TASK.md`.

- [ ] Labels show name and colour on Cards and in the dialog
- [ ] Adding and removing Labels on a Card takes effect on Save and counts as a change to the Card
- [ ] A new Label takes one of the design's colours; new and renamed Labels take effect at once, even if the dialog is cancelled
- [ ] Names are unique on a Board; Labels cannot be removed or recoloured
- [ ] The seed has the Card Labels from `TASK.md`

## Comments

Implemented on branch `task-board` (2837b9f); review fixes in a591e64.
