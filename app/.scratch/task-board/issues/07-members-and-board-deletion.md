# 07: Members and Board deletion

Spec: `.scratch/task-board/spec.md`

**What to build:** A Member sees who belongs to a Board. The Owner adds and removes Members and deletes the Board.

**Blocked by:** 02 (See, create and open Boards)

**Status:** resolved

- [ ] The Members button shows every Member and their role.
- [ ] The Owner adds a Member by the email address of an existing User. An unknown email, or someone already a Member, gives a message.
- [ ] The Owner removes a Member, who loses access on their next request and is taken away from the Board.
- [ ] The Owner can't be removed or replaced.
- [ ] Other Members see no management controls, and the server answers "Owner only" if they try.
- [ ] The Owner has a board menu with Delete board, which asks for confirmation and then returns to the overview.
- [ ] A Deleted board is gone from every overview and answers "not found". Its data is kept.
- [ ] API tests cover adding, removing, Owner-only refusals and deletion. Unit tests cover what each role may do.

## Answer

Implemented on branch `task-board`, commit 61201e6.
