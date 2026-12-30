# 04: Add and edit cards

**What to build:** A Member adds a Card to any List, opens it, edits its title, description and List, and saves or cancels. A Save that would overwrite someone else's change is refused.

**Blocked by:** 02

**Status:** resolved

Spec: `../spec.md`. The `data-testid` attributes and seed data are defined in `TASK.md`.

- [ ] `card-add`, `card-title-input` and `card-add-submit` inside a List add a Card at the bottom
- [ ] `card-dialog`, `card-dialog-title`, `card-dialog-description`, `card-dialog-list` and `card-dialog-save` work, laid out as in `reference/card.png`
- [ ] Save applies everything at once; Cancel discards
- [ ] Changing the List puts the Card at the bottom of that List, without changing other Cards
- [ ] A Save based on an old version of the Card is refused with a message, the typed text stays on screen, and reloading shows the other change
- [ ] The version and conflict check are built so that later card fields are covered by them
- [ ] Integration tests cover Save and the conflict

## Comments

Implemented on branch `task-board` (76bccb9); review fixes in a591e64.
