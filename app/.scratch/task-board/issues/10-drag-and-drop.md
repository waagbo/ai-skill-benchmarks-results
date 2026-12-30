# 10: Drag and drop cards

**What to build:** A Member drags a Card to a new position within its List or in another List.

**Blocked by:** 04

**Status:** resolved

Spec: `../spec.md`. The `data-testid` attributes and seed data are defined in `TASK.md`.

- [ ] The landing place is visible while dragging, as in `reference/board-annotated.png`
- [ ] The new position survives a reload, and other Cards keep their relative order
- [ ] A drag is refused, and the Board refreshed with a message, if the Card has since been moved or archived; other edits do not block it
- [ ] A move counts as a change for the card dialog's conflict check
- [ ] Ordering is unit tested and the move is covered by an integration test

## Comments

Implemented on branch `task-board` (721b26a); review fixes in a591e64.
