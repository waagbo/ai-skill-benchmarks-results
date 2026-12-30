# 02: Show a Viewer the Board without the controls that change it

**What to build:** A Viewer sees the whole Board and nothing that changes it: no add, edit, move, remove or restore controls, and a card dialog of plain text with a Close button. Dave, the seeded Viewer of *Website relaunch*, makes this visible at once. Part of the comments-viewers-live-updates spec (`.scratch/comments-viewers-live-updates/spec.md`).

**Blocked by:** 01

**Status:** resolved

- [ ] A Viewer has the Board on their overview and sees its Lists, Cards, Labels, Due dates, Checklist progress and Assignees
- [ ] A Viewer sees no add-card or add-list control, no List menu and no "Delete board", and cannot drag a Card
- [ ] A Viewer's card dialog shows every field as plain text, with a Close button only
- [ ] It has no `card-dialog-title`, `card-dialog-description`, `card-dialog-list`, `card-dialog-save` or `card-dialog-remove`, and no "Add a label" or "Assign a member"
- [ ] Whether a Checklist item is done is shown in words or by an icon, not by colour alone
- [ ] The "Members" and "Archived cards" dialogs open for a Viewer, without controls that change anything
- [ ] The filter works for a Viewer, and a Viewer can still create Boards of their own
- [ ] The avatars in the Board header include Viewers
- [ ] Owners and Editors see what they saw before
- [ ] An empty Development database is seeded with `dave@example.test` (Dave Holm, same password) as Viewer of *Website relaunch*
- [ ] A Development database that already has data gets Dave only if that User does not exist, as Viewer of the *Website relaunch* Alice owns if it is there and not deleted (of each, if there are several)
- [ ] Once Dave exists, a restart changes nothing, also after the Owner has removed him or changed his role
- [ ] Outside Development nothing is seeded
- [ ] Integration tests cover the seed on an empty and on a filled database, and a second start

## Comments

Resolved on branch `comments-viewers-live-updates`.
