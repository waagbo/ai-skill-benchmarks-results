# 11: Archive and restore cards

**What to build:** A Member removes a Card, finds it among the Archived Cards and restores it.

**Blocked by:** 04

**Status:** resolved

Spec: `../spec.md`. The `data-testid` attributes and seed data are defined in `TASK.md`.

- [ ] `card-dialog-remove` archives the Card without confirmation
- [ ] A view on the Board lists its Archived Cards
- [ ] Restore puts the Card at the bottom of its old List with all its fields
- [ ] Saving or dragging a Card that has since been archived is refused
- [ ] Integration tests cover archive and restore

## Comments

Implemented on branch `task-board` (606cf73); review fixes in a591e64.
