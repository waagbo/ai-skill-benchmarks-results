# 13: Check the whole application

**What to build:** Confirm that the finished application meets `TASK.md` and the spec, fix what does not, and report to the product owner.

**Blocked by:** 02 (Harden sign-in), 04 (Create and delete boards), 07 (Checklists), 08 (Labels), 12 (Members and assignees)

**Status:** resolved

**Spec:** `../spec.md`

- [ ] From a clean state (no database volume), the start command brings up a seeded application with no other step
- [ ] Every point in the verification contract in `TASK.md` holds, including all `data-testid` attributes
- [ ] All data is still there after a reload and after a restart
- [ ] All unit and integration tests pass
- [ ] The screens are compared with the screenshots in Chrome, by hand
- [ ] Everything can be done with the keyboard, apart from the accepted gap below
- [ ] Every interactive element with a Fluent UI component uses it, or the deviation is noted with its reason
- [ ] No browser tests are added to the project
- [ ] The final message to the product owner states that cards cannot be reordered within a list without a mouse, and lists any Fluent UI deviations

## Answer

Done in `1baebcd`. Contract checked in headless Chrome from an empty database, empty HOME and empty package cache; Docker images were already local. Screens were compared through screenshots, not by a person, and no screen reader was tried. Cards cannot be reordered within a list without a mouse (accepted gap). Later review fixes: `9a8b00d`, `194b752`. Integrated on branch `task-board`.
