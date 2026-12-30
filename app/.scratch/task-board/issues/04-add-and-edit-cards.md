# 04: Add Cards and edit them in the card dialog

**What to build:** A Member adds a Card to any List and opens it in the card dialog to edit its title, description and List. Nothing changes until Save. A save made from an out-of-date dialog is refused, so nobody overwrites another Member's change. Part of the task-board spec, see "Conflicting changes" there.

The dialog, its single save and the Card's version are the base that later tickets add their fields to.

**Blocked by:** 03

**Status:** resolved

- [ ] A Member can add a Card with a title to any List, and it goes to the bottom
- [ ] Each List shows its number of Cards
- [ ] Opening a Card shows the dialog, laid out as in the card screenshot, with title, description and List
- [ ] Save applies all the changes as one and closes the dialog
- [ ] Cancel and Escape discard all the changes
- [ ] An empty title is refused
- [ ] Choosing another List in the dialog moves the Card to the bottom of it, and this works by keyboard alone
- [ ] A save from an out-of-date dialog is refused and changes nothing
- [ ] After a refused save the dialog says why, keeps what was typed and offers Reload
- [ ] The seed has the Cards of `TASK.md` in their Lists, and "Design the pricing page" has the description from the card screenshot
- [ ] The Card and dialog elements used here carry the `data-testid` and `data-card-title` attributes from the contract
- [ ] A non-Member cannot see or change the Cards
- [ ] Unit tests cover the placement of Cards, and integration tests cover adding, saving, moving by List, refused saves and access

## Comments

Resolved on branch `task-board`.
