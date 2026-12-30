# 08: Check the finished application

**What to build:** A pass over the whole application against `TASK.md`, `FOLLOW-UP.md`, the screenshots, the task-board spec and the comments-viewers-live-updates spec (`.scratch/comments-viewers-live-updates/spec.md`), fixing what does not match. The screens are tried with two Users signed in side by side. The product owner has an automated check, so the verification contract has to match exactly. No browser tests are added to the repository.

**Blocked by:** 01, 02, 03, 04, 05, 06, 07

**Status:** resolved

- [ ] With no existing database, `dotnet run --project src/TaskBoard.AppHost` alone gives a working, seeded application on `http://localhost:5080`
- [ ] A database made through the AppHost by the version before this feature (the commit that added `FOLLOW-UP.md`) is upgraded on start, keeps everything and gets Dave
- [ ] Every `data-testid` of both contracts, and `comment-delete`, is present and works as described
- [ ] The seed matches the tables in `TASK.md` and `FOLLOW-UP.md`
- [ ] The three features of `FOLLOW-UP.md` and features 1 to 11 of `TASK.md` work in a real browser
- [ ] While one User types in each kind of field, the other changes, removes and demotes, and no typed text is lost
- [ ] With a Board open, stopping and starting the server is recovered from without a reload
- [ ] Dragging works while changes arrive
- [ ] It works at a width of 1024 pixels, and the board and card dialog have been compared with the screenshots
- [ ] It has been tried in current Chrome, Edge and Firefox, and any browser that could not be run is reported
- [ ] All unit and integration tests pass
- [ ] The final message lists every place where a Fluent UI component exists but is not used, with the reason

## Comments

### Fluent UI components that exist but are not used

Every button, checkbox, radio, text field, select, menu, link and dialog on screen is a Fluent component, with the
exception of the "Reload" link in the last row.

| Where | Component not used | Reason |
| --- | --- | --- |
| Errors and notices beside their controls (sign-in, names, card title, checklist item, comments, labels, members, "This card was changed by someone else", refused move) and the panel showing typed text back | `FluentMessageBar`, `FluentValidationMessage`, `FluentField` messages | Short text with the alert or status role next to what it is about; a bar with icon is not in the design |
| Due date (`FluentDatePicker` is used, with the native render style) | The picker's own calendar (`FluentCalendar`) | The browser's date field can be typed in and has a calendar with "Clear" |
| App header and Board header | `FluentLayout`, `FluentAppBar` | Plain `<header>` with scoped CSS, to match the screenshots |
| Columns, rows and lines of the pages, dialogs and Board | `FluentStack`, `FluentGrid`, `FluentSpacer`, `FluentDivider` | Scoped CSS gives the spacing of the screenshots and the layout at 1024 pixels |
| Headings and text | `FluentText`, `FluentLabel` | Real heading and paragraph elements, styled with their component |
| List panels and Card faces | `FluentCard` | A Card is one `FluentButton`, so that all of it opens by click and keyboard; a List is a drop zone |
| Card counts of Lists, comment count, Checklist progress and Due date on a Card | `FluentBadge`, `FluentCounterBadge` | The design shows them as plain text; `card-comment-count` is the number alone |
| Hints on icon buttons, avatars and Card faces | `FluentTooltip` | The `title` attribute does it without an element per hint |
| "Add a label" and "Assign a member" (checkboxes shown in place) | `FluentPopover`, `FluentAutocomplete`, `FluentCombobox` | In place keeps the dialog's tab order and Escape simple, and Labels can be added and renamed there |
| Comments, Members, Archived cards and Checklist items | `FluentDataGrid` | Short lists, not tables |
| Dragging (`FluentDragContainer` and `FluentDropZone` are used) | `FluentSortableList` | Cards move between Lists and land above the Card they are dropped on, which the drop zones give |
| "Loading…" and the unhandled-error bar in `index.html` | `FluentSpinner`, `FluentLink`, `FluentErrorBoundary` | Shown before the app has started or after it has failed, when components may not render |

Resolved on branch `comments-viewers-live-updates`.
