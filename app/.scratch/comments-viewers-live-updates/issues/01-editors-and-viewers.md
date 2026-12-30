# 01: Make Members Editors or Viewers

**What to build:** A Member is the Owner, an Editor or a Viewer. The Owner picks Editor or Viewer when adding someone and can change it later in the "Members" dialog. The server refuses every change from a Viewer. Today's database upgrades with everything kept and today's Members as Editors. Part of the comments-viewers-live-updates spec (`.scratch/comments-viewers-live-updates/spec.md`).

Hiding the controls from Viewers is ticket 02. Until then a Viewer still sees them, and using one fails.

**Blocked by:** task-board 14, "Take the Board lock on every write" (`.scratch/task-board/issues/14-lock-the-board-on-every-write.md`)

**Status:** resolved

- [ ] New migrations turn every stored Member role into Editor and leave the Owner as Owner; existing migrations are unchanged
- [ ] An integration test builds a database with the migrations that exist before this ticket, fills it with data, starts the application on it, and finds everything kept
- [ ] The "Members" dialog shows each Member's role to every Member
- [ ] Adding a Member takes a role, with Editor preselected
- [ ] The Owner can change a Member between Editor and Viewer; the Owner's own role cannot be changed, and nobody else can be made Owner
- [ ] Only the Owner can change roles, and the server enforces it
- [ ] A Viewer can read the Board, a Card and the Archived cards; every other request on the Board is refused as forbidden, in the one place all Board requests pass, so a new endpoint is covered without asking
- [ ] An integration test finds every such route from the server's own route list, as `AccessTests` does, and shows that a Viewer is refused
- [ ] The role is checked while the Board's lock is held, and changing a role or removing a Member takes the same lock
- [ ] Changing an Editor to Viewer unassigns them from every Card, Archived cards included, and raises those Cards' versions; changing back restores nothing
- [ ] Only the Owner and Editors are offered as Assignees, and the server refuses to newly assign a Viewer
- [ ] An Editor can do everything on the Board except manage Members and delete it
- [ ] Removing a Viewer works like removing an Editor
- [ ] Unit tests cover what each role may do
- [ ] `docs/development.md` says where Viewers are refused

## Comments

Resolved on branch `comments-viewers-live-updates`.
