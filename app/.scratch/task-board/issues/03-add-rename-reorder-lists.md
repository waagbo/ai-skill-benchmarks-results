# 03: Add, rename and reorder lists

**What to build:** A Member adds a List, renames it and moves it left or right from its menu.

**Blocked by:** 02

**Status:** resolved

Spec: `../spec.md`. The `data-testid` attributes and seed data are defined in `TASK.md`.

- [ ] `list-add`, `list-name-input` and `list-add-submit` add a List at the end
- [ ] The List menu renames, moves left and moves right; the order survives a reload
- [ ] Empty names are refused, and non-Members cannot change Lists

## Comments

Implemented on branch `task-board` (e97f8a0); review fixes in a591e64.
