The spec is implemented on the `task-board` branch and all 13 tickets are marked `resolved`. On the final merge the build succeeded, with 56 unit and 75 integration tests passing. There's no remote, so I didn't open a PR, and nothing is merged into `main`. Start it with `dotnet run --project src/TaskBoard.AppHost`.

**Deviation to report:** without a mouse, a Card can be moved between Lists but not reordered within one. The spec accepts this.

**Not tried**
- **Browsers:** only headless Chrome was used. Firefox couldn't be downloaded under the network policy, and Edge isn't installed.
- **Drag image:** the tilted card shown while dragging doesn't appear in headless Chrome, so check it by hand.
- **Some UI flows:** the final check didn't click through List rename, Member removal, Label create or rename, Checklist item rename or remove, or restoring a Card whose List was removed. Some were tried while their tickets were built.

## Code review

**Standards**
- **Fixed:** a component name using a word the glossary avoids ("Column"), duplicated error handling and ordering code, and the hand-built Card tile, which is now a `FluentCard`.
- **Left for you to decide:** removing a Checklist item deletes its row. The spec calls this an ordinary edit, but ADR-0002 opens with "nothing is ever deleted permanently". You may want the ADR to say so explicitly.

**Spec** (no significant violations)
- **Fixed:** edge cases with two people adding or moving Lists at once, adding the same Member twice, dropping onto a Card someone else had moved, and saving a Card someone else had archived.
- **Left as is:** the seeded pricing page Card has a description that `TASK.md` doesn't list. The anti-forgery token endpoint is open without sign-in, because sign-in needs it.

## Choices you might want to change
- **Added controls:** the design doesn't show "Archived cards", "Delete board", "Clear filter", unassign, or Checklist rename and remove.
- **Layout and dates:** at 1024 px the filter wraps to a second row. Due dates on Cards show no year.
- **Test-first:** not all tests were written before their code.

## Housekeeping
- **Untracked files:** `.scratch/`, `docs/`, `CLAUDE.md` and `GLOSSARY.md` were untracked when I started and still are, so the ticket updates aren't in any commit.
- **Worktrees and volumes:** the agent worktrees are removed. Development database volumes named `taskboard.apphost-*-postgres-data` are still in Docker, and you can delete them.
