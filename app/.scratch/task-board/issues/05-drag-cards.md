# 05: Drag Cards

**Spec:** `.scratch/task-board/spec.md`. Also read `TASK.md`, `GLOSSARY.md` and `reference/`.

**Blocked by:** 04

**Status:** resolved

**What to build:** A Member drags Cards within a List and between Lists, as in `reference/board-annotated.png`.

- [x] While dragging, the place where the Card will land is shown
- [x] The new position survives a reload
- [x] A move names the target List and the Card to place it before, or the end of the List
- [x] A drag to another List counts as a change for a stale Save; a move within a List does not
- [x] A move that fails tells the User and shows the Board as it really is
- [ ] Works in current Chrome, Edge and Firefox (only headless Chrome was tried)
- [x] Unit tests cover move placement; integration tests cover moving

## Answer

Merged into `task-board` in b83b464. The build and all tests pass. Dragging was tried only in headless Chrome, not in Edge or Firefox.
