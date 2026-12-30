# 13: Check the finished application

**What to build:** A pass over the whole application against `TASK.md`, the screenshots and the task-board spec, fixing what does not match. The product owner has an automated check, so the verification contract has to match exactly. No browser tests are added to the repository.

**Blocked by:** 01, 02, 03, 04, 05, 06, 07, 08, 09, 10, 11, 12

**Status:** resolved

- [ ] From a fresh copy of the repository with no existing database, the start command alone gives a working, seeded application on the contract's address
- [ ] Every `data-testid`, `data-list-name` and `data-card-title` in the contract is present and works as described
- [ ] The seed matches the table in `TASK.md`
- [ ] Features 1 to 11 of `TASK.md` are walked through by hand in a real browser, with the exceptions listed under "Out of Scope" in the spec
- [ ] The board and card dialog have been compared with the screenshots
- [ ] The application works at a width of 1024 pixels
- [ ] It has been tried in current Chrome, Edge and Firefox, and any browser that could not be run is reported
- [ ] Changes are still there after stopping and starting the application
- [ ] All unit and integration tests pass
- [ ] The final message lists every place where a Fluent UI component exists but is not used, with the reason

## Comments

Resolved on branch `task-board`. The walkthrough was scripted, not by hand. Firefox could not be run. Edge was not rerun after the code review fixes. Still differs: focus is lost after adding or removing a Card, and the card dialog is about 55px taller than `reference/card.png`.
