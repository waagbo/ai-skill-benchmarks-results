# 03: Add, rename and reorder Lists

**What to build:** A Board shows its Lists side by side in their order. Members add a List, and rename it or move it left or right from its "⋯" menu. Removing a List comes in ticket 06. Part of the task-board spec.

**Blocked by:** 02

**Status:** resolved

- [ ] A new Board has no Lists
- [ ] A Member can add a List with a name, and it becomes the last one
- [ ] A Member can rename a List from its menu
- [ ] A Member can move a List left or right from its menu, and cannot move it past either end
- [ ] Names and order are the same after a reload
- [ ] Lists scroll sideways when they do not fit
- [ ] A non-Member cannot see or change the Lists
- [ ] The seed has *Backlog*, *In progress*, *Review* and *Done* in that order
- [ ] The List elements carry the `data-testid` and `data-list-name` attributes from the contract
- [ ] Unit tests cover the placement of Lists, and integration tests cover adding, renaming, moving and access

## Comments

Resolved on branch `task-board`.
