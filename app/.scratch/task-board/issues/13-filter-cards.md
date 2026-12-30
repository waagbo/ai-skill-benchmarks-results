# 13: Filter cards

**What to build:** A Member narrows the visible Cards by text and by Label.

**Blocked by:** 06

**Status:** resolved

Spec: `../spec.md`. The `data-testid` attributes and seed data are defined in `TASK.md`.

- [ ] `filter-text` matches title and description, ignoring case
- [ ] With several Labels selected, Cards with any of them show; text and Labels must both match
- [ ] List header counts follow the filter, and the filter is not stored
- [ ] Filtering rules are unit tested

## Comments

Implemented on branch `task-board` (9875617); review fixes in a591e64.
