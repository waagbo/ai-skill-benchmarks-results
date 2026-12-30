# 04: Add and edit a Card

**Spec:** `.scratch/task-board/spec.md`. Also read `TASK.md`, `GLOSSARY.md` and `reference/`.

**Blocked by:** 02

**Status:** resolved

**What to build:** A Member adds a Card to a List, opens it and edits its title, description and List in the Card dialog (`reference/card.png`).

- [x] A Card can be added to any List and needs a title
- [x] Changes apply only on Save; Cancel discards them
- [x] Choosing another List puts the Card at the bottom of it, using the keyboard alone if wanted; an unchanged List keeps the Card's position
- [x] Saving a stale Card is refused and changes nothing; the User is told why and can reload it
- [x] The Card's version changes when its content or List changes, not when other Cards shift around it
- [x] The `data-testid` attributes for adding a Card and for the dialog's title, description, List and Save match `TASK.md`
- [x] Integration tests cover editing, the stale Save and refusal for non-Members

## Answer

Merged into `task-board` in merge commit `e0e6f68`. Build: 0 warnings, 0 errors. Tests: 14 Domain and 48 API passed.
