# 05: Drag and drop

Spec: `.scratch/task-board/spec.md`

**What to build:** A Member drags a Card to a new place in its List or in another List, sees where it will land, and finds it there after a reload.

**Blocked by:** 04 (Cards and the Card dialog)

**Status:** resolved

- [ ] Cards can be dragged within a List and between Lists, including into an empty List.
- [ ] While dragging, the landing place is marked, as in `reference/board-annotated.png`.
- [ ] A move says "into this List, before this Card" or "at the end", never a numeric index.
- [ ] If the Card to land before has left that List, the move is refused and the Board reloads.
- [ ] A drag does not check the version, but raises the moved Card's version, so an older open dialog can't save over it. Other Cards' versions don't rise.
- [ ] Simultaneous moves leave every List with one consistent order.
- [ ] Clicking a Card still opens it.
- [ ] Dragging is tried in the running application in Chrome, Edge and Firefox. Any that could not be tried is reported.
- [ ] API and unit tests cover moves within and between Lists and the refused move.

## Answer

Implemented on branch `task-board`, commit 2b9e5a2.
Not tried in Firefox: it could not be obtained on the build machine.
