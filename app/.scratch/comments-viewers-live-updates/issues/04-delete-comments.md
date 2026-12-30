# 04: Delete a Comment

**What to build:** An Editor deletes their own Comments and the Owner deletes any, after confirming. A Deleted comment disappears but is kept (ADR-0001). Part of the comments-viewers-live-updates spec (`.scratch/comments-viewers-live-updates/spec.md`).

**Blocked by:** 03

**Status:** resolved

- [ ] The Owner can delete any Comment on the Board; an Editor only their own; a Viewer none, not even one they wrote as an Editor
- [ ] The server enforces this
- [ ] The delete button carries `comment-delete`, sits inside `comment`, and is there only for those who may use it
- [ ] Deleting asks for confirmation, then takes effect at once without `card-dialog-save`; the Comment's text is not rendered as markup in the question
- [ ] Unsaved Card edits and unsent comment text stay as they are, and the Card's version does not change
- [ ] The Comment is no longer sent to any browser or counted on the Card, but is still stored
- [ ] Deleting a Comment that is already deleted counts as done
- [ ] Comments cannot be edited
- [ ] Unit tests cover who may delete which Comment, and integration tests cover deleting and refusals

## Comments

Resolved on branch `comments-viewers-live-updates`.
