# 02: Open a Board

**Spec:** `.scratch/task-board/spec.md`. Also read `TASK.md`, `GLOSSARY.md` and `reference/`.

**Blocked by:** 01

**Status:** resolved

**What to build:** A Member opens a Board from the overview and sees it as in `reference/board.png`: Lists in order, each with its Cards.

- [x] Lists and Cards show in their stored order, and each List shows its total Card count
- [x] Card faces show Labels (colour and name), Due Date, Checklist progress and Assignee initials with full names available
- [x] An Overdue Card stands out in colour and with the word "overdue"; a Card due today is not Overdue, judged by the viewer's date
- [x] A completed Checklist looks different from an unfinished one
- [x] A User who is not a Member gets the same answer as for a Board that does not exist
- [x] The `data-testid` and `data-*` attributes for the Board title, Lists and Cards match `TASK.md`
- [x] Unit tests cover Overdue and Checklist progress; integration tests cover Board access

## Answer

Implemented in `4697fa5` (Open a Board), merged into `task-board` by `42b4f36`. Build is clean; 14 domain and 28 API tests pass.
