# 03: Open a board

**What to build:** A member opens a board from its tile and sees its lists and cards as in `reference/board.png`: labels, due dates, overdue marking, checklist progress and assignees. Anyone else gets nothing.

**Blocked by:** 01 (Sign in, see your boards, sign out)

**Status:** resolved

**Spec:** `../spec.md`

- [ ] An empty development database is seeded with all the seed data in `TASK.md`: lists, cards, the five labels in the reference colours, due dates relative to the day of seeding, checklist items and assignees
- [ ] *Design the pricing page* has the description and checklist items shown in `reference/card.png`
- [ ] The board shows its name, member avatars, and its lists in order, each with its card count
- [ ] Cards show their labels by name and colour, in the order they were added
- [ ] A due date shows as day and month. From the day after it, by the viewer's local date, it stands out and says "overdue", in every list
- [ ] Checklist progress shows as "3 of 5", looks different when complete and is absent when there are no items
- [ ] Assignees show as initials, in a colour that stays the same for each user
- [ ] A user who is not a member gets "not found" for the board, the same as for a board that does not exist
- [ ] The attributes `board-title`, `list` with `data-list-name`, and `card` with `data-card-title` are present
- [ ] Unit tests cover overdue and checklist progress. Integration tests cover reading a board as a member and as a non-member

A development database seeded by an earlier ticket is not empty, so it has to be recreated to get the new seed data.

## Answer

Built in `5b06a54` and `757ba3c`. Later review fixes: `9a8b00d`, `194b752`. Integrated on branch `task-board`.
