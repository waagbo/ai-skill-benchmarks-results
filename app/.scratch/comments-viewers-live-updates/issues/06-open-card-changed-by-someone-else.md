# 06: Tell the User when someone else changes the open Card

**What to build:** A card dialog that is open when someone else changes its Card says so and offers to load the new version. Nothing the User typed is touched until they choose to. New Comments appear in the dialog by themselves. Part of the comments-viewers-live-updates spec (`.scratch/comments-viewers-live-updates/spec.md`).

**Blocked by:** 03, 05

**Status:** resolved

- [ ] Within 5 seconds of another's change to the Card, the dialog says that the card was changed by someone else and offers the new version, also when nothing has been typed, and also to a Viewer
- [ ] The Card's fields stay as they were until the User loads the new version
- [ ] The User's own Comment, a new Label or a reorder within the List brings up no such message
- [ ] Save and "Remove card" from an old version are refused; edits are never merged
- [ ] Loading the new version replaces the Card's fields and keeps the unsent Comment and a half-typed Label name or rename
- [ ] Comments added by others appear in the open dialog without disturbing what is being typed
- [ ] Lists, Labels and Members to choose from update, without changing what has been typed, ticked or chosen
- [ ] Someone ticked as Assignee who has since become a Viewer or been removed is still shown, so that they can be unticked
- [ ] A Card archived by someone else leaves its dialog open, saying the card is no longer on the board, with the typed text in place; nothing can be saved or submitted, and the dialog does not close by itself

## Comments

Resolved on branch `comments-viewers-live-updates`.
