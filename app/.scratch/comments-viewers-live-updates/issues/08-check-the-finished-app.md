# 08: Check the finished application

**What to build:** A pass over the whole application against `FOLLOW-UP.md`, `TASK.md` and the comments-viewers-live-updates spec, fixing what does not match. The product owner has an automated check, so the verification contract has to match exactly. No browser tests are added to the repository.

**Blocked by:** 01, 02, 03, 04, 05, 06, 07

**Status:** resolved

- [ ] From a fresh copy of the repository with no existing database, the start command alone gives a working, seeded application on the contract's address
- [ ] A database made by the version before this work (commit `3416c73`), with data added by hand, is upgraded by starting the new version on it: everything is still there, Members are Editors and Dave is added
- [ ] Every `data-testid` and data attribute in both verification contracts is present and works as described
- [ ] The seed matches the tables in `TASK.md` and `FOLLOW-UP.md`
- [ ] The three new features are walked through in a real browser with two Users side by side, and changes arrive within 5 seconds
- [ ] Features 1 to 11 of `TASK.md` still work
- [ ] It has been tried in current Chrome, Edge and Firefox, and any browser that could not be run is reported
- [ ] All unit and integration tests pass
- [ ] The notes for developers describe what this work added
- [ ] The final message lists every place where a Fluent UI component exists but is not used, with the reason

## Comments

Resolved on branch `comments-viewers-live-updates`.

Not done: Firefox could not be run (not installed, and the network policy blocked Playwright's download).
