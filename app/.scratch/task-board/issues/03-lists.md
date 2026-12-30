# 03: Lists

Spec: `.scratch/task-board/spec.md`

**What to build:** A Member sees a Board's Lists side by side in a fixed order, adds a List, renames it and moves it left or right. Seeding only fills an empty database, so reset the local database to see new seed data.

**Blocked by:** 02 (See, create and open Boards)

**Status:** resolved

- [ ] Each List has `list` and `data-list-name`, and shows its name and number of Cards.
- [ ] `list-add` opens a form with `list-name-input` and `list-add-submit`. A new List goes last.
- [ ] Each List has a menu with Rename, Move left and Move right. Lists are not dragged.
- [ ] A name can't be empty, longer than 200 characters or already used on the Board, ignoring case. The User is told why.
- [ ] A List is reachable only through its own Board, and only by Members.
- [ ] *Website relaunch* is seeded with Backlog, In progress, Review and Done.
- [ ] Changes are still there after a reload.
- [ ] The layout matches the screenshots.
- [ ] API and unit tests cover adding, renaming, ordering and taken names.

## Answer

Implemented on branch `task-board`, commit bb28667.
