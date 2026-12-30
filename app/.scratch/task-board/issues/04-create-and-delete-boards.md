# 04: Create and delete boards

**What to build:** A user creates a board from the overview and becomes its Owner. The Owner can delete the board, which takes it away from all its members while its data is kept.

**Blocked by:** 03 (Open a board)

**Status:** resolved

**Spec:** `../spec.md`

- [ ] Creating a board needs a non-empty name. The creator becomes its Owner and a member
- [ ] A new board has the five reference labels and no lists
- [ ] An overview with no boards shows how to create one
- [ ] The Owner has a control on the board to delete it, and must confirm
- [ ] Other members have no such control, and the server refuses them
- [ ] A deleted board is gone from every overview and is "not found" by any route
- [ ] A deleted board is marked, not physically deleted, and cannot be restored in the application
- [ ] The attributes `board-create`, `board-name-input` and `board-create-submit` are present
- [ ] Integration tests cover creating, deleting by the Owner and the refusal for other members

## Answer

Built in `7520c31` (merged at `9005964`). That a deleted board's data is kept has no test, because the API cannot show it. Later review fixes: `9a8b00d`, `194b752`. Integrated on branch `task-board`.
