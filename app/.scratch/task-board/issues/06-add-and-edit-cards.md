# 06: Add and edit cards

**What to build:** A member adds a card to a list, opens it, and edits its title, description, due date and list in the dialog shown in `reference/card.png`. Changes are saved together, and a save never silently overwrites someone else's change.

**Blocked by:** 03 (Open a board)

**Status:** resolved

**Spec:** `../spec.md`

- [ ] A new card needs a non-empty title and goes to the bottom of its list
- [ ] Clicking a card, or activating it with the keyboard, opens the dialog
- [ ] Nothing changes until **Save**, which saves everything in one request, completely or not at all, and closes the dialog
- [ ] **Cancel** and Escape discard the edits, and clicking outside the dialog does nothing
- [ ] Saving with an empty title is refused with a message
- [ ] The due date can be set, changed and cleared
- [ ] Changing the **List** field moves the card to the bottom of that list, without needing a mouse. Otherwise the card keeps its position
- [ ] Every card has a version. It changes when the card's content or list changes, not when cards are only reordered within a list or a list is renamed
- [ ] A save with an old version is refused. The dialog stays open with the user's text and offers **Reload**
- [ ] Non-members are refused
- [ ] A failed change is reported, and the board shows what is actually stored
- [ ] The attributes `card-add`, `card-title-input`, `card-add-submit`, `card-dialog`, `card-dialog-title`, `card-dialog-description`, `card-dialog-list` and `card-dialog-save` are present
- [ ] Integration tests cover adding, saving, moving by list and a conflicting save

## Answer

Built in `19d57d8`. Later review fixes: `9a8b00d`, `194b752`. Integrated on branch `task-board`.
