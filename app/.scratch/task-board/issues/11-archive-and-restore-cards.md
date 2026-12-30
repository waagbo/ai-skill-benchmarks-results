# 11: Archive and restore cards

**What to build:** **Remove card** archives a card. A member sees the board's archived cards and restores them.

**Blocked by:** 05 (Manage lists), 10 (Drag cards)

**Status:** resolved

**Spec:** `../spec.md`

- [ ] **Remove card** archives at once, without confirmation. The card is kept as last saved, and unsaved edits are discarded
- [ ] Removing with an old version is refused, the same way as saving
- [ ] An **Archived cards** button on the board shows each archived card's title and former list, with **Restore**. Archived cards cannot be opened or edited there
- [ ] A restored card goes to the end of its former list, or of the first list if the former one has been removed
- [ ] With no lists, restoring is unavailable and the screen says why
- [ ] A list whose only cards are archived can be removed
- [ ] Dragging a card that has been archived is refused. Saving one is refused, and **Reload** says it was archived and closes the dialog
- [ ] Archived cards do not appear on the board or in list counts
- [ ] Non-members are refused
- [ ] The attribute `card-dialog-remove` is present
- [ ] Unit tests cover where a restored card goes. Integration tests cover archiving, restoring and the refusals

## Answer

Built in `7c97557`. Later review fixes: `9a8b00d`, `194b752`. Integrated on branch `task-board`.
