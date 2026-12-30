# 11: Assignees

Spec: `.scratch/task-board/spec.md`

**What to build:** A Member assigns Members to a Card and unassigns them, and sees on each Card who is on it. Seeding only fills an empty database, so reset the local database to see new seed data.

**Blocked by:** 04 (Cards and the Card dialog), 07 (Members and Board deletion)

**Status:** resolved

- [ ] "Assign a member" picks among the Board's Members. Assigning and unassigning wait for Save.
- [ ] The server refuses anyone who is not a Member.
- [ ] Cards show Assignee initials, with names available to screen readers and on hover.
- [ ] Removing a Member unassigns them from all the Board's Cards, archived ones included if archiving exists, and raises those Cards' versions.
- [ ] Seeded Assignees are those in `TASK.md`.
- [ ] API tests cover assigning, refusing a non-Member and unassignment on removal.

## Answer

Implemented on branch `task-board`, commit de5ed71.
