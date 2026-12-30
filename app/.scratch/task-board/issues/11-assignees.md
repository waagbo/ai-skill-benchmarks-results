# 11: Assignees

**What to build:** In the card dialog a Member assigns one or more Members to a Card and unassigns them, and the Card shows who is on it. Removing a Member from the Board also unassigns them. Part of the task-board spec.

**Blocked by:** 06, 10

**Status:** resolved

- [ ] The dialog has "Assigned to" and "Assign a member" as in the card screenshot, and Assignees can be unassigned
- [ ] Only Members of the Board can be assigned, and the server enforces this
- [ ] The change applies on Save and changes the Card's version
- [ ] A Card shows its Assignees' initials, with their names available to assistive technology
- [ ] Removing a Member unassigns them from every Card on the Board, including Archived cards, and changes those Cards' versions
- [ ] Adding the same User again does not bring the assignments back
- [ ] The seed assigns the Cards as in `TASK.md`
- [ ] Integration tests cover assigning, refusal of non-Members and unassigning on removal

## Comments

Resolved on branch `task-board`.
