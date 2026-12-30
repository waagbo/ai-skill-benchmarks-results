# 05: Manage lists

**What to build:** A member adds, renames, reorders and removes the lists of a board.

**Blocked by:** 03 (Open a board)

**Status:** resolved

**Spec:** `../spec.md`

- [ ] A new list needs a non-empty name and appears on the right
- [ ] The list's menu offers *Rename*, *Move left*, *Move right* and *Remove*, and works with the keyboard
- [ ] A list with cards cannot be removed, and the screen says why
- [ ] A removed list is marked, not physically deleted
- [ ] For list names and list order, the last change wins
- [ ] Simultaneous changes to order on one board cannot corrupt it
- [ ] Non-members are refused every list operation
- [ ] A failed change is reported, and the board shows what is actually stored
- [ ] Changes are still there after a reload
- [ ] The attributes `list-add`, `list-name-input` and `list-add-submit` are present
- [ ] Integration tests cover add, rename, move, remove and the refusal to remove a list with cards

## Answer

Built in `2750998` (merged at `55cfee1`). Later review fixes: `9a8b00d`, `194b752`. Integrated on branch `task-board`.
