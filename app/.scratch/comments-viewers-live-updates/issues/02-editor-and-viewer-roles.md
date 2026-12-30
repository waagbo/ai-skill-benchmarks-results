# 02: Editor and Viewer roles

**What to build:** The Owner chooses whether a Member is an Editor or a Viewer when adding them in the Members dialog, and can change it later. Today's Members become Editors. The server refuses every change from a Viewer, and a Viewer cannot be an Assignee. Part of the comments-viewers-live-updates spec. Hiding the controls a Viewer may not use is ticket 04; until then they are refused when used.

**Blocked by:** None (can start immediately)

**Status:** resolved

- [ ] The Owner picks Editor or Viewer when adding a Member, with Editor preselected, and can change it on each Member's row
- [ ] The Members dialog shows every Member's role
- [ ] Only the Owner can add, change or remove; no one can be made Owner, and the Owner's role cannot change
- [ ] An Editor can do everything else on the Board that a Member could before
- [ ] Every request from a Viewer that changes something on a Board is refused as forbidden, checked in one place for all Board requests, so that new ones are covered
- [ ] A role change applies to the Member's very next request, even with the Board already open
- [ ] Making an Editor a Viewer unassigns them from every Card on the Board, Archived cards included, and gives each of those Cards a new version
- [ ] Viewers are not offered as Assignees, and a save that would newly assign one is refused, also when it races with the role change
- [ ] A new migration turns every stored Member role into Editor; the existing migrations are unchanged
- [ ] A test brings a database to the last migration that exists before this work, fills it as today's version would, starts the new server and finds everything still there, with the Members now Editors
- [ ] Unit tests cover what each role may do, including being assigned
- [ ] Integration tests against a real PostgreSQL database cover the refusals, the role changes and the unassigning

## Comments

Resolved on branch `comments-viewers-live-updates`.
