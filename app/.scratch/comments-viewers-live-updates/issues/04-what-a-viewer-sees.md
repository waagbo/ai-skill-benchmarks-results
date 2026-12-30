# 04: What a Viewer sees

**What to build:** A Viewer sees the whole Board and none of the controls that change it. The seeded User Dave is a Viewer of *Website relaunch*. Part of the comments-viewers-live-updates spec.

**Blocked by:** 01, 02

**Status:** resolved

- [ ] The Board is on the Viewer's overview, with its Lists, Cards, Labels, Due dates, progress, Assignees and numbers of Comments
- [ ] There is no way to add, rename, move or remove a List, or to add or drag a Card
- [ ] A Card opens in a dialog showing title, description, List, Due date, Labels, Checklist, Assignees and Comments as plain text, with only a Close button
- [ ] That dialog has none of `card-dialog-title`, `card-dialog-description`, `card-dialog-list`, `card-dialog-save`, `card-dialog-remove`, `comment-input` or `comment-submit`
- [ ] The Members dialog shows the Members and their roles, with no way to add, change or remove
- [ ] The Archived cards can be seen, with no way to restore them
- [ ] The text and Label filters work as for others
- [ ] An empty database in `Development` is seeded with Dave as `FOLLOW-UP.md` says
- [ ] In `Development`, a database with data but no Dave User gets Dave, as a Viewer of every Board called *Website relaunch* that Alice owns and has not deleted; with none, he is on no Board
- [ ] Once Dave exists, start-up changes nothing for him, so a removed Dave stays removed
- [ ] Outside `Development` nothing is seeded
- [ ] Integration tests against a real PostgreSQL database cover both ways of seeding Dave, including on an upgraded database
- [ ] Tried in a real browser signed in as Dave

## Comments

Resolved on branch `comments-viewers-live-updates`.
