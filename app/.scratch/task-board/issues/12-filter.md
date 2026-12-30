# 12: Filter Cards

**Spec:** `.scratch/task-board/spec.md`. Also read `TASK.md`, `GLOSSARY.md` and `reference/`.

**Blocked by:** 05

**Status:** resolved

**What to build:** A Member narrows the visible Cards by text and Label.

- [x] Text matches title and description, ignoring case
- [x] With several Labels selected, Cards with any of them show; text and Labels must both match
- [x] Selected Labels are recognisable without relying on colour
- [x] Clearing the filter shows everything; the filter is not saved
- [x] List counts keep showing the total
- [x] Dragging while filtered places the Card before the visible Card it was dropped on
- [x] The `data-testid` for the text filter matches `TASK.md`
- [x] Unit tests cover filter matching

## Answer

Merged into `task-board` in `98951e4`.
