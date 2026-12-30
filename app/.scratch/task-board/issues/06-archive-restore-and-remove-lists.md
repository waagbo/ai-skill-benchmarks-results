# 06: Archive and restore Cards, and remove Lists

**What to build:** "Remove card" archives a Card. An "Archived cards" button in the Board header (beside "Members" once that exists) lists the Archived cards so they can be restored. A List with no Cards other than Archived cards can be removed from its menu, and comes back if one of them is restored. Nothing is destroyed (ADR-0001). Part of the task-board spec.

**Blocked by:** 05

**Status:** resolved

- [ ] "Remove card" takes the Card off the Board at once, without asking for confirmation
- [ ] "Remove card" from an out-of-date dialog is refused
- [ ] The Archived cards are shown newest first, each with its title, former List and a Restore button
- [ ] A restored Card goes to the bottom of its List with its fields as they were
- [ ] A save or a drag of a Card that has meanwhile been archived is refused
- [ ] A List can be removed from its menu only when it holds no Cards other than Archived cards, and the server enforces this
- [ ] Restoring a Card whose List was removed brings the List back as the last List
- [ ] Archived cards and Removed lists are still stored
- [ ] A non-Member cannot see, archive or restore Cards
- [ ] The remove button carries the `data-testid` from the contract
- [ ] Unit tests cover when a List can be removed, and integration tests cover archiving, restoring and List removal

## Comments

Resolved on branch `task-board`.
