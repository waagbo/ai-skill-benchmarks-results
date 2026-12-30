# 09: Owner controls

**What to build:** The Owner adds and removes Members and deletes the Board.

**Blocked by:** 08

**Status:** resolved

Spec: `../spec.md`. The `data-testid` attributes and seed data are defined in `TASK.md`.

- [ ] The Owner adds an existing User by email, and is told when no User has that email
- [ ] Removing a Member ends their access and unassigns them, which changes the version of the affected Cards
- [ ] The Owner cannot be removed, and Members cannot remove themselves
- [ ] The Owner deletes a Board after confirming; it is hidden from everyone but kept, and seeding does not treat the database as empty
- [ ] The server refuses these actions from other Members, covered by integration tests

## Comments

Implemented on branch `task-board` (57d7aa2); review fixes in a591e64.
