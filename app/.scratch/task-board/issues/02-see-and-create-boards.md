# 02: See and create boards

**What to build:** After signing in, a User sees the Boards they are a Member of, creates a new one and opens a Board showing its Members, Lists and Card titles.

**Blocked by:** 01

**Status:** resolved

Spec: `../spec.md`. The `data-testid` attributes and seed data are defined in `TASK.md`.

- [ ] The overview shows one `board-tile` per Board of the User; `board-create`, `board-name-input` and `board-create-submit` create one with the User as Owner
- [ ] A new Board has no Lists and has the Labels Content, Design, Development, Marketing and Research
- [ ] *Website relaunch* is seeded with its Owner, Member, Lists and Cards in order (titles only; later tickets add the other fields, so reset the development database after changing the seed)
- [ ] The Board shows `board-title`, Member initials, and `list` and `card` elements with their data attributes, styled as in the screenshots
- [ ] A non-Member gets the same answer as for a Board that does not exist, covered by an integration test

## Comments

Implemented on branch `task-board` (6a9c24f); review fixes in a591e64.
