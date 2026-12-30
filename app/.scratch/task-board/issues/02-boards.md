# 02: See, create and open Boards

Spec: `.scratch/task-board/spec.md`

**What to build:** After signing in, a User sees the Boards they belong to, creates a new one and opens it. The Board page shows its name and Member initials. Only Members can reach it. Seeding only fills an empty database, so reset the local database to see new seed data.

**Blocked by:** 01 (Start the app and sign in)

**Status:** resolved

- [ ] The overview shows one `board-tile` per Board the User belongs to, containing its name. Opening it shows the Board with `board-title`.
- [ ] A User with no Boards sees an empty overview and can create one.
- [ ] `board-create` opens a form with `board-name-input` and `board-create-submit`. The creator becomes the Owner.
- [ ] A Board name can't be empty or longer than 200 characters.
- [ ] A non-Member, and anyone asking for a Board that doesn't exist, gets "not found".
- [ ] *Website relaunch* is seeded with Alice as Owner and Bob as Member.
- [ ] API tests cover that each User sees only their own Boards and that a non-Member gets "not found". Unit tests cover name validation.

## Answer

Implemented on branch `task-board`, commit b8ad7d9.
