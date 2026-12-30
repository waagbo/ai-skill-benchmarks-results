# 09: Members and Assignees

**Spec:** `.scratch/task-board/spec.md`. Also read `TASK.md`, `GLOSSARY.md` and `reference/`.

**Blocked by:** 04

**Status:** resolved

**What to build:** The Owner manages who is on the Board, and Members assign each other to Cards.

- [x] Every Member can see who is on the Board
- [x] The Owner adds a Member by the email address of an existing User, and is told if there is none; no email is sent
- [x] The Owner can remove a Member, who loses access and is unassigned from the Board's Cards, Archived Cards included
- [x] The Owner cannot be removed, and other Members cannot add or remove anyone
- [x] Only Members can be assigned; assigning applies on Save and is covered by the stale Save check
- [x] Integration tests cover the Owner and Member permissions

## Answer

Members and Assignees merged into `task-board` in merge commit `1dcd003`.
