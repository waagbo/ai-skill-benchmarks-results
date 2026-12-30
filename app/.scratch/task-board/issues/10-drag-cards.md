# 10: Drag cards

**What to build:** A member drags cards within a list and between lists. A move based on an outdated board is refused and does not undo someone else's move.

**Blocked by:** 05 (Manage lists), 06 (Add and edit cards), 09 (Filter cards)

**Status:** resolved

**Spec:** `../spec.md`

- [ ] A card can be dragged with a mouse to any position in any list, including an empty one
- [ ] While dragging, a placeholder shows where the card will land, as in `reference/board-annotated.png`
- [ ] The new place is still there after a reload
- [ ] With a filter on, a card dropped on a visible card lands just before it, and one dropped at the end of a list goes to the end of the whole list. Hidden cards keep their order
- [ ] A move is refused if the card has been moved to another list or the target list has been removed. The user is told and the board reloads
- [ ] If the card to place it before is no longer in the target list, the card goes to the end
- [ ] A move to another list changes the card's version. Reordering within a list does not
- [ ] Simultaneous moves cannot corrupt the order
- [ ] A failed move is reported, and the board shows what is actually stored
- [ ] Non-members are refused
- [ ] Unit tests cover where a moved card lands, including with a filter on. Integration tests cover moves and refused moves

## Answer

Built in `469b957` (merged at `073fe98`). Later review fixes: `9a8b00d`, `194b752`. Integrated on branch `task-board`.
