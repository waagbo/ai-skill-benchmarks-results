# 05: Drag Cards within and between Lists

**What to build:** A Member drags a Card to another place in its List or into another List, sees where it will land, and finds it there after a reload. A drag of a Card that someone else has meanwhile moved is refused. Part of the task-board spec.

**Blocked by:** 04

**Status:** resolved

- [ ] A Card can be dragged up and down within its List
- [ ] A Card can be dragged to a chosen place in another List, including an empty one
- [ ] While dragging, the landing place and the dragged Card look as in the annotated screenshot
- [ ] Clicking a Card still opens it, and dragging it does not
- [ ] The new place is kept after a reload
- [ ] Reordering within a List does not change the Card's version, and moving to another List does
- [ ] A drag is refused if the Card is no longer in the List the Member saw it in, and the Member is told and can reload the Board
- [ ] A Fluent UI drag-and-drop component is used if version 5.1 has one
- [ ] Unit tests cover placement, and integration tests cover moving and refused moves

## Comments

Resolved on branch `task-board`. Dragging was tried with browser drag automation, not a physical mouse.
