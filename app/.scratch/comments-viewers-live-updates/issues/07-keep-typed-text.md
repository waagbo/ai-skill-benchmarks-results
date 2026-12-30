# 07: Keep typed text when its field has to go

**What to build:** Nothing another person does throws away what a User is typing. When the field has to go, because the User became a Viewer or was removed, or the Board or List is gone, the text is shown back to them to copy. Role changes take effect on an open screen at once. Part of the comments-viewers-live-updates spec (`.scratch/comments-viewers-live-updates/spec.md`).

**Blocked by:** 02, 06

**Status:** resolved

- [ ] A User made a Viewer loses the controls within 5 seconds; an open card dialog turns read-only, with the unsaved text shown beside it
- [ ] A Viewer made an Editor gains the controls without reloading, also in an open card dialog
- [ ] A removed Member, and anyone whose Board is deleted, is taken off the Board at once, card dialog included, and finds their unsaved text on the page they land on
- [ ] Losing access to a Board no longer reloads the whole page
- [ ] Text typed into the new-card or rename form of a List that someone removes is shown back
- [ ] This covers every field on a Board where text is typed, including unsent Comments
- [ ] The text shown back can be copied, cannot be saved from there, and stays until dismissed
- [ ] It is forgotten on sign-out
- [ ] Closing a dialog or form yourself drops what was typed in it, as before; the unsent Comment is the exception

## Comments

Resolved on branch `comments-viewers-live-updates`.
