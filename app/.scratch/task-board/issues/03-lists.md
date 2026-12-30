# 03: Lists

**What to build:** Members see a Board's Lists in order, and add, rename, reorder and remove them.

**Blocked by:** 02

**Status:** resolved

- [x] A new List goes last; a new Board has none
- [x] The List "…" menu offers rename, move left, move right and remove
- [x] A List holding Cards cannot be removed and the Member is told why; Archived cards do not count
- [x] A removed List is hidden, not destroyed (ADR-0002)
- [x] Seed data includes the four Lists
- [x] The `data-testid` and `data-list-name` attributes for Lists are present
- [x] Unit tests cover ordering and the List removal rule
