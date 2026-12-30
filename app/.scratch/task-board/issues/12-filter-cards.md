# 12: Filter Cards

**What to build:** A Member narrows the visible Cards by text and by Label, using the controls in the Board header, and can still drag Cards while filtered. Part of the task-board spec.

**Blocked by:** 05, 07

**Status:** resolved

- [ ] Text matches the title or description, ignoring case
- [ ] The Board's Labels are shown in alphabetical order and can be switched on and off
- [ ] Which Labels are selected is clear without relying on colour
- [ ] With several Labels selected, Cards with any of them are shown
- [ ] Text and Label filters apply together
- [ ] Each List's count shows the Cards currently visible
- [ ] The filter is gone after a reload
- [ ] With a filter on, a dragged Card lands just above the Card it is dropped on, or at the bottom of the List when dropped at its end
- [ ] The text filter carries the `data-testid` from the contract
- [ ] Unit tests cover filtering and placement among hidden Cards

## Comments

Resolved on branch `task-board`.
