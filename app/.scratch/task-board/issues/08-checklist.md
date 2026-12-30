# 08: Checklist

**Spec:** `.scratch/task-board/spec.md`. Also read `TASK.md`, `GLOSSARY.md` and `reference/`.

**Blocked by:** 04

**Status:** resolved

**What to build:** A Member works with a Card's one Checklist in the Card dialog.

- [x] Items can be added, ticked, unticked, renamed and removed
- [x] The dialog shows a progress bar and a count, and the Card face shows the count after Save
- [x] Changes apply only on Save and are covered by the stale Save check
- [x] Integration tests cover saving a Checklist

## Answer

Merged into `task-board` in `74fa8ad`, keeping ticket 06's Due Date, Labels and 409 on unique violations. Build clean; 95 tests pass (14 domain, 81 API). The dialog and Card face were not checked in a browser.
