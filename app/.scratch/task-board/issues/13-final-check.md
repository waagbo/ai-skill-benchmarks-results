# 13: Final check against TASK.md

**What to build:** The finished application is checked against `TASK.md`, the spec and the design.

**Blocked by:** 05, 06, 07, 08, 09, 10, 11, 12

**Status:** resolved

- [x] Screens match `reference/` and work down to 1024 px wide on Chrome, Edge and Firefox, or what could not be tried is reported
- [x] Every `data-testid` and seed data row in `TASK.md` is verified
- [x] A clean start and a restart both work and keep data
- [x] Every interactive element uses a Fluent UI component where one exists, or the deviation is explained
- [x] The final message reports deviations, including that Cards cannot be reordered within a List without a mouse
