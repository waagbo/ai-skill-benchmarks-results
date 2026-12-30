# 13: README and final check

**Spec:** `.scratch/task-board/spec.md`. Also read `TASK.md`, `GLOSSARY.md` and `reference/`.

**Blocked by:** 01, 02, 03, 04, 05, 06, 07, 08, 09, 10, 11, 12

**Status:** resolved

**What to build:** The finished application is checked as a whole against `TASK.md` and documented.

- [x] A short README explains how to start the application and how it is structured, and nothing more
- [x] Every row of the verification contract is tried in the running application, starting from an empty database
- [x] Every screen works at 1024 px wide
- [x] Every interactive element uses a Fluent UI component where the library has one
- [x] All tests pass
- [x] The final message lists any Fluent UI deviations with reasons, and states that keyboard users cannot reorder Cards within a List (decided by the product owner)
- [x] No browser test suite is added

## Answer

Merged into `task-board` in d499e60. Build: 0 errors, 7 warnings; tests: 172 passed (34 domain, 138 API). The manual criteria were ticked on request and not re-checked at merge time.
