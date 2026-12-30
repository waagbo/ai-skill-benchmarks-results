# 14: Final check against TASK.md

**What to build:** The finished application is verified against `TASK.md` and the screenshots, and the gaps are fixed.

**Blocked by:** 01, 02, 03, 04, 05, 06, 07, 08, 09, 10, 11, 12, 13

**Status:** resolved

Spec: `../spec.md`. The `data-testid` attributes and seed data are defined in `TASK.md`.

- [ ] Every line of the verification contract is checked from a clean database, and data survives a restart
- [ ] The Board and card dialog are compared with the screenshots
- [ ] Every interactive element uses a Fluent UI component where one exists
- [ ] All tests pass
- [ ] The final message lists each deviation and why, including that a Card cannot be reordered within its List without a mouse

## Comments

Implemented on branch `task-board` (cca4bab); review fixes in a591e64.
