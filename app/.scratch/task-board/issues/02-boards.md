# 02: Create, open and delete Boards

**What to build:** After signing in, a User sees the Boards they are a Member of and can create one, becoming its Owner. Opening a Board shows its name and its Members' avatars. Only Members can open it. The Owner can delete it, which takes it away from everyone while keeping its contents (ADR-0001). Part of the task-board spec.

**Blocked by:** 01

**Status:** resolved

- [ ] The overview shows one tile per Board the User is a Member of, ordered by name
- [ ] A User with no Boards can still create one
- [ ] A new Board needs a name, and its creator is its Owner
- [ ] Opening a Board shows its name and Member avatars, and the Board is still there after a reload
- [ ] A request from a non-Member gets the same answer as a request for a Board that does not exist
- [ ] The Owner sees "Delete board" and is asked to confirm, and no other Member sees it
- [ ] The server refuses deletion by a Member who is not the Owner
- [ ] A Deleted board is hidden from every Member and cannot be opened, and its data is still stored
- [ ] The seed has *Website relaunch* with Alice as Owner and Bob as Member, and no Board for Carol
- [ ] The overview and Board elements carry the `data-testid` attributes from the contract
- [ ] Unit tests cover what each role may do, and integration tests cover access by role and Board deletion

## Comments

Resolved on branch `task-board`.
