# 07: Keep typed text that can no longer be saved

**What to build:** A role change shows on an open Board within 5 seconds. Text someone was typing that can no longer be saved, although they can still see the Board, stays where it can be read and copied, with the reason. Part of the comments-viewers-live-updates spec.

**Blocked by:** 04, 06

**Status:** resolved

- [ ] A Member made a Viewer while the Board is open gets the Viewer's view of the page and its open dialogs, and one made an Editor again gets the controls back
- [ ] A card dialog with nothing typed becomes the Viewer's dialog
- [ ] Unsaved changes in a card dialog, an unposted Comment or a Label name stay readable when the User is made a Viewer, with the reason and no way to save
- [ ] The same holds for a new Card title, a new List name or a List's new name being typed
- [ ] It also holds for a new Card title or a List's new name when someone else removes that List
- [ ] Once the User closes such text, it is gone
- [ ] A User who can no longer see the Board, or is signed out, is still taken away at once
- [ ] The rule for the card dialog covers the role, with unit tests for both Viewer rows of the table in the spec
- [ ] Tried in a real browser with two Users side by side

## Comments

Resolved on branch `comments-viewers-live-updates`.
