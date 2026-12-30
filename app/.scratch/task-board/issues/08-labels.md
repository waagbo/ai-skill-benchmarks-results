# 08: Labels

**What to build:** From the card dialog, a member puts labels on a card and takes them off, and creates and renames the board's labels.

**Blocked by:** 06 (Add and edit cards)

**Status:** resolved

**Spec:** `../spec.md`

- [ ] **Add a label** offers the board's labels, and ways to create one or rename one
- [ ] A new label gets a name and one of the five reference colours. The colours have names in the picker, and there are no custom colours
- [ ] Label names are non-empty and unique on the board, ignoring case
- [ ] Creating and renaming take effect at once, even if the dialog is then cancelled
- [ ] Putting a label on a card and taking it off wait for **Save**
- [ ] A rename shows on every card that has the label, and does not change any card's version
- [ ] A change to a card's labels by someone else makes an older save be refused
- [ ] Labels cannot be removed from a board
- [ ] Non-members are refused
- [ ] Integration tests cover creating, renaming, duplicate names and changing a card's labels

## Answer

Built in `d1288ef`. Later review fixes: `9a8b00d`, `194b752`. Integrated on branch `task-board`.
