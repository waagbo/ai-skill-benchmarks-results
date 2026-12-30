# 04: Cards and the Card dialog

Spec: `.scratch/task-board/spec.md`

**What to build:** A Member adds a Card to a List, opens it, edits its title and description, moves it with the List field and saves or cancels. A save never overwrites someone else's change. Seeding only fills an empty database, so reset the local database to see new seed data.

**Blocked by:** 03 (Lists)

**Status:** resolved

- [ ] Inside a List, `card-add` opens a form with `card-title-input` and `card-add-submit`. A new Card goes to the bottom.
- [ ] Each Card has `card` and `data-card-title`. It opens `card-dialog` by click and by keyboard.
- [ ] The dialog has `card-dialog-title`, `card-dialog-description`, `card-dialog-list` and `card-dialog-save`, plus Cancel, laid out as in `reference/card.png`.
- [ ] Nothing changes until Save. Cancel and Esc discard without a warning.
- [ ] Saving with another List puts the Card at the bottom of it. Otherwise its position stays.
- [ ] A save with a stale version is refused and changes nothing. The dialog says someone else changed the Card and offers to reload, discarding the draft.
- [ ] The version is the application's own, and rises only when that Card itself changes.
- [ ] A title can't be empty or longer than 200 characters. A description holds at most 10,000.
- [ ] A Card is reachable only through its own Board, and only by Members.
- [ ] The eight Cards in `TASK.md` are seeded in their Lists, with the description of *Design the pricing page* from `reference/card.png`.
- [ ] API tests cover saving, moving by List, stale saves and access. Unit tests cover ordering.

## Answer

Implemented on branch `task-board`, commit 019b451.
