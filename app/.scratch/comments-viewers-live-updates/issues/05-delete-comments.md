# 05: Delete Comments

**What to build:** An Editor deletes their own Comments, and the Owner deletes any Comment on the Board, after confirming. A Deleted comment is kept but no longer shown or counted (ADR-0001). Part of the comments-viewers-live-updates spec.

**Blocked by:** 01, 02

**Status:** resolved

- [ ] A Comment has a delete control only for those who may delete it: the Owner for any, an Editor for their own, a Viewer for none
- [ ] Deleting asks for confirmation, and happens at once, whether or not the Card is saved afterwards
- [ ] A Deleted comment is no longer shown, and the Card's number goes down, disappearing at zero
- [ ] It stays stored, and the app offers no way to see or restore it
- [ ] The server refuses anyone else, including its author once made a Viewer
- [ ] Deleting does not change the Card's version
- [ ] Unit tests cover who may delete which Comment
- [ ] Integration tests against a real PostgreSQL database cover deleting and the refusals

## Comments

Resolved on branch `comments-viewers-live-updates`.
