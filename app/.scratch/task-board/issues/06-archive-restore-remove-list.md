# 06: Remove and restore Cards, remove Lists

Spec: `.scratch/task-board/spec.md`

**What to build:** A Member removes a Card, finds it among the Archived cards and restores it. A Member removes a List that has no Cards. Nothing is erased.

**Blocked by:** 04 (Cards and the Card dialog)

**Status:** resolved

- [ ] `card-dialog-remove` takes the Card off the Board in one click, without confirmation, discarding any unsaved draft.
- [ ] An "Archived cards" button next to Members lists each Archived card's title and old List, with Restore. Any Member can use it.
- [ ] A restored Card goes to the bottom of its old List. If that List has been removed, the User picks another. With no Lists, restoring waits until one is added.
- [ ] Archiving and restoring raise the Card's version, and an older open dialog can't save.
- [ ] Archived cards are not on the Board or in a List's count.
- [ ] The List menu has Remove. It is unavailable, with an explanation, while the List has Cards. Archived cards don't count, and the server enforces the rule.
- [ ] A removed List is only marked. Its name still shows for its Archived cards and can be used again.
- [ ] API tests cover archive, restore, restore after the List is removed, and refusal to remove a List with Cards. Unit tests cover the List removal rule.

## Answer

Implemented on branch `task-board`, commit aed35b2.
