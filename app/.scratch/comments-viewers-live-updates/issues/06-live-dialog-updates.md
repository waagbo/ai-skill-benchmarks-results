# 06: Open dialogs update live

**What to build:** The card, Members and Archived cards dialogs follow others' changes within 5 seconds, without ever throwing away what someone is typing. See "The card dialog while the Board changes" in the comments-viewers-live-updates spec. Its rows about becoming a Viewer are ticket 07.

**Blocked by:** 01, 03

**Status:** resolved

- [ ] The Members and Archived cards dialogs update while open, and a Member's email being typed stays
- [ ] In an open card dialog, Comments and the names of Labels, Lists and Members update
- [ ] When someone else changes the Card and nothing has been typed, the dialog takes the new version
- [ ] When something has been typed, it stays, the dialog says that someone else changed the Card and offers to load the new version, and saving stays refused until then
- [ ] When someone else archives the Card, the dialog stays open, keeps what was typed, says the Card is no longer on the Board and offers no save, even if nothing was typed
- [ ] The User's own save, removal or Comment is never reported as someone else's change, even if the update arrives before the answer to their request
- [ ] Updating or loading a new version never clears the comment field or a Label name being typed, or closes the Label picker on them
- [ ] A rule in the rules library decides what the dialog does, with unit tests for each of these cases
- [ ] Tried in a real browser with two Users side by side

## Comments

Resolved on branch `comments-viewers-live-updates`.
