# 12: Members and assignees

**What to build:** Members assign each other to cards. The Owner adds members by email address and removes them.

**Blocked by:** 06 (Add and edit cards), 11 (Archive and restore cards)

**Status:** resolved

**Spec:** `../spec.md`

- [ ] **Assign a member** in the card dialog offers only members of the board. A card can have several assignees, and they can be unassigned
- [ ] Assignment changes wait for **Save**, and a change by someone else makes an older save be refused
- [ ] **Members** shows who belongs to the board and who the Owner is
- [ ] The Owner adds an existing user by email address, with clear messages for an unknown address and for someone already a member. No email is sent
- [ ] The Owner removes a member, who is then unassigned from all the board's cards, including archived ones
- [ ] A removed member who still has the board open is sent to the overview at their next action
- [ ] Other members see no controls for adding or removing, and the server refuses them
- [ ] The Owner cannot be removed, ownership cannot be transferred and members cannot leave on their own
- [ ] Integration tests cover assigning, adding, removing, unassignment and the refusals

## Answer

Built in `1721c29`. Members are read together with the board rather than from a separate endpoint. Later review fixes: `9a8b00d`, `194b752`. Integrated on branch `task-board`.
