# 10: Manage Members

**What to build:** The "Members" button opens a dialog listing the Board's Members and showing who the Owner is. The Owner adds a Member by typing the email of an existing User, and removes Members. Part of the task-board spec.

**Blocked by:** 02

**Status:** resolved

- [ ] Every Member can see the list of Members
- [ ] The Owner can add an existing User by email, and that User then sees the Board
- [ ] The Owner is told when no User has the email, or the User is already a Member
- [ ] The Owner can remove a Member, who can no longer see or change the Board, even with it already open
- [ ] The Owner cannot be removed
- [ ] Other Members see no controls for adding or removing, and the server refuses such requests
- [ ] The avatars in the Board header follow the changes
- [ ] No email is sent
- [ ] Unit tests cover what each role may do, and integration tests cover adding, removing and refusals

## Comments

Resolved on branch `task-board`.
