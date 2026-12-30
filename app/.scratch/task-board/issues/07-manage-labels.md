# 07: Add and rename Labels

**Spec:** `.scratch/task-board/spec.md`. Also read `TASK.md`, `GLOSSARY.md` and `reference/`.

**Blocked by:** 06

**Status:** resolved

**What to build:** A Member adds a Label to the Board and renames existing ones.

- [x] A new Label takes a name and one of the five reference colours; there are no custom colours
- [x] Names are required and unique within the Board; two Labels may share a colour
- [x] A rename shows on every Card with that Label
- [x] Labels cannot be removed from the Board
- [x] Integration tests cover adding, renaming and the name rules

## Answer

Merged into `task-board` in 4605e21. Members can add and rename Labels; build is clean and all 168 tests pass.
