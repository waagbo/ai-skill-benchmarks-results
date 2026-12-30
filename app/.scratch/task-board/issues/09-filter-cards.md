# 09: Filter cards

**What to build:** A member narrows the visible cards by text and by label.

**Blocked by:** 03 (Open a board)

**Status:** resolved

**Spec:** `../spec.md`

- [ ] The text filter matches title and description, ignoring case
- [ ] The board's labels are offered in alphabetical order. With several selected, a card shows if it has any of them
- [ ] A card must match both the text and the labels
- [ ] A selected label filter is shown by more than colour, and works with the keyboard
- [ ] List counts show the cards currently visible
- [ ] The filter is not saved: it is gone after a reload or after leaving the board
- [ ] The attribute `filter-text` is present
- [ ] Unit tests cover filter matching

## Answer

Built in `8f49a44`. Later review fixes: `9a8b00d`, `194b752`. Integrated on branch `task-board`.
