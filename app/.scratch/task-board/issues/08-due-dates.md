# 08: Due dates

**What to build:** A Member sets, changes and clears a Card's Due date in the card dialog. The Card shows it, and an Overdue card stands out and says so. Part of the task-board spec.

**Blocked by:** 04

**Status:** resolved

- [ ] The dialog has a Fluent UI date field that can be set, changed and cleared
- [ ] The change applies on Save and changes the Card's version
- [ ] A Due date is a calendar date and shows the same day in any time zone
- [ ] A Card shows its Due date like "30 Dec"
- [ ] From the day after its Due date a Card shows as in the screenshot, with the word "overdue", in whichever List it is
- [ ] A Card due today is not Overdue, going by the date in the viewer's browser
- [ ] The seeded Due dates are relative to the day of seeding, as in `TASK.md`
- [ ] Unit tests cover Overdue for yesterday, today, tomorrow and no Due date, and integration tests cover saving and clearing

## Comments

Resolved on branch `task-board`.
