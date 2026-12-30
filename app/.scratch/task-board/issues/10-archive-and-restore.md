# 10: Archive and restore Cards

**Spec:** `.scratch/task-board/spec.md`. Also read `TASK.md`, `GLOSSARY.md` and `reference/`.

**Blocked by:** 03, 04

**Status:** resolved

**What to build:** A Member removes a Card from the Board, finds it among the Archived Cards and restores it.

- [x] "Remove card" archives at once, without confirmation; nothing is deleted permanently
- [x] Any Member can see the Board's Archived Cards from a button on the Board
- [x] A restored Card goes to the bottom of its List with its content intact
- [x] If its List has been removed, the Member picks another
- [x] Archived Cards do not stop a List from being removed
- [x] Saving or moving a Card that was archived in the meantime is refused
- [x] The `data-testid` for removing a Card matches `TASK.md`
- [x] Integration tests cover archiving and restoring

## Answer

Merged into `task-board` in `29b0d53`. The test that removing a Member unassigns them from Archived Cards, left over from ticket 09, is in `8535003`.
