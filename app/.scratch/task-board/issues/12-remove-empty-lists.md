# 12: Remove empty lists

**What to build:** A Member removes a List that has no active Cards.

**Blocked by:** 03, 11

**Status:** resolved

Spec: `../spec.md`. The `data-testid` attributes and seed data are defined in `TASK.md`.

- [ ] The List menu removes a List whose only Cards, if any, are archived; the List is hidden but kept
- [ ] Removing a List with active Cards is refused with a reason
- [ ] Restoring a Card whose List was removed asks which List to use, and says so if the Board has none
- [ ] Integration tests cover both removal outcomes and the restore

## Comments

Implemented on branch `task-board` (1c9712f); review fixes in a591e64.
