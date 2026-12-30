# 08: Assignees

**What to build:** A Member assigns and unassigns Members on a Card, and the Board shows their initials.

**Blocked by:** 04

**Status:** resolved

Spec: `../spec.md`. The `data-testid` attributes and seed data are defined in `TASK.md`.

- [ ] The dialog assigns several Members and unassigns them, applied on Save and covered by the conflict check
- [ ] Only Members of the Board can be assigned, enforced by the server
- [ ] Cards show Assignee initials
- [ ] The seed has the assignments from `TASK.md`

## Comments

Implemented on branch `task-board` (de7e29c); review fixes in a591e64.
