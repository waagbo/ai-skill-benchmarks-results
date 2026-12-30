# 13: Check the whole app

Spec: `.scratch/task-board/spec.md`

**What to build:** Run the finished application from an empty database as the product owner's check will, and fix what fails. No browser tests are added to the repository.

**Blocked by:** 05 (Drag and drop), 06 (Remove and restore Cards, remove Lists), 09 (Due dates), 10 (Checklists), 11 (Assignees), 12 (Filter)

**Status:** resolved

- [ ] From an empty database, the one command in `TASK.md` starts everything.
- [ ] Every element in the `TASK.md` verification contract has its attributes and works in a real browser.
- [ ] The seed data matches `TASK.md`.
- [ ] Screens match the screenshots, and screens not shown follow the same style.
- [ ] The application works in a window 1024 pixels wide in Chrome, Edge and Firefox.
- [ ] Changes survive a reload and a restart.
- [ ] Each interactive element with a Fluent UI counterpart uses it.
- [ ] Nothing beyond sign-in is reachable without a session, and there are no content security policy violations.
- [ ] All tests pass.
- [ ] The final message lists any deviation from Fluent UI with its reason, and anything that could not be checked.

## Answer

Implemented on branch `task-board`, commit bbfea2e.
Not tried in Firefox: it could not be obtained on the build machine.
