# 05: Due dates

**What to build:** A Member sets, changes or clears a Due date, and the Board shows it, marking Overdue Cards.

**Blocked by:** 04

**Status:** resolved

Spec: `../spec.md`. The `data-testid` attributes and seed data are defined in `TASK.md`.

- [ ] The dialog has a Fluent date field, saved with the rest of the Card
- [ ] Cards show the date; Overdue Cards are marked with the word "overdue" and colour
- [ ] A Card is Overdue from the day after its Due date in the viewer's time zone, covered by unit tests at the boundary
- [ ] The seed has the Due dates from `TASK.md`, relative to the day of seeding

## Comments

Implemented on branch `task-board` (0c2d83f); review fixes in a591e64.
