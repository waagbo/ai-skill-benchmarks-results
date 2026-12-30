# 09: Due dates

Spec: `.scratch/task-board/spec.md`

**What to build:** A Member sets, changes or clears a Card's Due date. The Card shows it, and an Overdue Card stands out. Seeding only fills an empty database, so reset the local database to see new seed data.

**Blocked by:** 04 (Cards and the Card dialog)

**Status:** resolved

- [ ] The dialog has a Fluent UI date field. The change waits for Save and can clear the date.
- [ ] A Due date is stored and sent as a date without a time.
- [ ] A Card shows its date like "30 Dec".
- [ ] A Card is Overdue from the day after the date, by the browser's local date, in any List. It is highlighted and says "overdue".
- [ ] Seeded dates are those in `TASK.md`, relative to the server's local date on the day of seeding.
- [ ] Unit tests cover the day before, of and after the Due date. API tests cover setting and clearing it.

## Answer

Implemented on branch `task-board`, commit 01d679a.
