# 11: Delete a Board

**Spec:** `.scratch/task-board/spec.md`. Also read `TASK.md`, `GLOSSARY.md` and `reference/`.

**Blocked by:** 02

**Status:** resolved

**What to build:** The Owner deletes a Board.

- [x] Deleting asks for confirmation
- [x] The Board disappears from every Member's overview and can no longer be read or changed
- [x] It is kept in the database; there is no restore screen
- [x] Only the Owner can delete
- [x] Integration tests cover permissions and access after deletion

## Answer

Implemented in 5840504 (Delete a Board), merged into `task-board` in f2eb1c7. Deleting marks the Board as deleted and keeps the record. Build succeeded and all 44 tests passed after the merge.
