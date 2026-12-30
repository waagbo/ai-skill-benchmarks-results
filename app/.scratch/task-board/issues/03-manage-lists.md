# 03: Manage Lists

**Spec:** `.scratch/task-board/spec.md`. Also read `TASK.md`, `GLOSSARY.md` and `reference/`.

**Blocked by:** 02

**Status:** resolved

**What to build:** A Member adds, renames, reorders and removes Lists.

- [x] A List can be added and renamed; names are required and unique within the Board
- [x] "Move left" and "Move right" in the List's menu change the order, and work with the keyboard
- [x] A List with no Cards on the Board can be removed; it is kept in the database and hidden
- [x] Removing a List with Cards is refused with an explanation
- [x] Changes survive a reload
- [x] The `data-testid` attributes for adding a List match `TASK.md`
- [x] Integration tests cover ordering, name rules and removal rules

## Answer

Manage Lists was built in `b9b4de7` and merged into `task-board` with merge commit `ba4c856`.
