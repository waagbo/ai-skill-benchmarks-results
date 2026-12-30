# Story: Task board

Status: done
Category: enhancement

## Story

Small teams organise their work as cards in lists on a shared board. After signing in, people see their boards, add lists and cards, and move cards as work progresses. They see at a glance what is overdue, how far each card is and who has it.

## Functional Requirements

### Sign-in

- Users sign in with email and password.
- Without signing in, only the sign-in page is available.
- A wrong password, an unknown email and a locked account all give the same message, which mentions the lock.
- 5 failed attempts lock an account for 5 minutes.
- "Sign out" returns to the sign-in page.
- A session ends on sign-out, on closing the browser, or after 14 days without use.

### Boards and members

- A board has one owner and any number of other members. Below, "member" includes the owner.
- The overview shows the boards you are a member of, sorted by name.
- Any signed-in user can create a board and becomes its owner.
- A new board has no lists and no labels.
- "Task board" in the top bar opens the overview.
- Only members can see or change a board. Others get "Board not found", as for a board that does not exist.
- The board header shows the members' initials and a "Members" button that lists them and marks the owner.
- Only the owner adds a member, by typing the email address of an existing user, ignoring case.
- An unknown address, or one already on the board, gives a message saying which.
- Only the owner removes members. The owner cannot be removed, and ownership cannot be transferred.
- Removing a member unassigns them from every card on the board, archived cards included.
- Only the owner can delete the board, from the board header, after a confirmation.
- A deleted board disappears for everyone. Nothing on it is erased, and the app offers no restore.

### Lists

- Lists stand side by side in a fixed order, each showing its name and the number of cards shown in it.
- Members add a list, which goes to the right end.
- Members rename a list, and move it left or right, from its "…" menu.
- A list can be removed only when it has no cards. Archived cards do not count.

### Cards and the card dialog

- "Add a card" in a list takes a title and puts the card at the bottom.
- A card has a title, a description, labels, a due date, a checklist and assignees.
- On the board, a card shows its labels, title, due date, checklist progress ("3 of 5") and assignees' initials.
- A completed checklist shows its progress in green.
- Clicking a card, or pressing Enter on it, opens the dialog, laid out as in `reference/card.png`.
- Descriptions are plain text, and line breaks are kept.
- Checklist items can be added, ticked, renamed and removed. They stay in the order added.
- A card can have several assignees, all of them members of the board.
- Nothing edited in the dialog is stored until "Save", which also closes it. New and renamed labels are the exception.
- "Cancel" and Escape discard unsaved edits without asking. Clicking outside the dialog does nothing.

### Moving cards

- Cards can be dragged within a list and between lists, with a placeholder showing where the card will land.
- Without a mouse, the dialog's "List" field moves a card. On "Save" it goes to the bottom of the chosen list.
- A drag is stored at once. If it fails, the card returns to its place and a message says so.

### Removed cards

- "Remove card" archives the card at once, without confirmation. Unsaved edits are discarded.
- "Archived cards" in the board header lists them, newest first, with title, former list and "Restore".
- An archived card is opened only by restoring it.
- "Restore" puts the card at the bottom of its former list, with everything it had.
- If that list is gone, the card goes to the first list. With no lists, a message asks you to add one.
- Archived cards are not shown, counted or filtered on the board, and are never erased.

### Labels

- Each board has its own labels. Members add and rename them under "Add a label" in the card dialog.
- A label has a name and one of the five label colours in the reference design. There are no custom colours.
- A label keeps its colour and cannot be deleted. It can be taken off a card.
- Label names are unique on a board, ignoring case, so colour is never the only difference.

### Due dates

- A due date is a date without a time, and can be cleared.
- A card is overdue from the day after its due date, by the viewer's own date, in every list.
- An overdue date stands out in red and says "overdue", as in the reference.

### Filter

- The text filter shows cards whose title or description contains the text, ignoring case.
- With several labels selected, cards that have any of them are shown.
- With text and labels together, a card must match both.
- The filter is not saved. Cards can be moved while it is on, and hidden cards keep their order.

### Changes that meet

- The dialog shows the card as it is when opened.
- "Save" is refused if someone else has since edited the card or moved it to another list.
- After a refusal, typed text stays until "Reload" replaces it with the current card.
- Saving a card someone else has archived is refused with "This card was removed".
- "Remove card" works even if the card has changed, because the change is kept in the archive.
- Dragging a card that someone else has since moved or archived is refused, with "Reload".
- When two people rename the same list or label, the last rename wins.

### Limits

- Board, list and label names have up to 100 characters.
- Card titles and checklist items have up to 200 characters.
- Descriptions have up to 10,000 characters.
- Names, titles and checklist items cannot be blank. Surrounding spaces are trimmed.
- There is no limit on the number of boards, lists, cards, labels, members or checklist items.

### Screens

- The screens look like the screenshots in `reference/`.
- They work from 1024 pixels wide in current Chrome, Edge and Firefox. Lists that do not fit scroll sideways.
- Loading shows a spinner. An empty overview or archive says that it is empty.
- A failed load shows a message and "Retry".
- A failed change shows a message and keeps what was typed.
- A request without an answer after 30 seconds counts as failed.
- A submit button is disabled while its request runs, so a double click creates one thing.
- Deleting a board is the only action that asks for confirmation.
- An ended session leads to the sign-in page, and unsaved input is lost.
- Everything except reordering cards within a list works with the keyboard, with visible focus.

### Stored data

- Changes survive a reload and a restart.
- A change is saved completely or not at all.
- At start, the application waits for the database.
- After a database outage, the application works again without a restart.
- In `Development`, an empty database gets the seed data in `TASK.md`, with its five labels.
- Seeded "Design the pricing page" has the description and checklist in `reference/card.png`.

### What to build first

Sign in as Alice, open *Website relaunch*, add a card to Backlog, and find it there after a reload and a restart.

### Not in this version

- Self-registration, password change or reset, and email of any kind.
- A record of who did what.
- Live updates.
- Phones, tablets and touch dragging.
- Reordering cards within a list without a mouse, and dragging lists.
- Renaming or restoring boards, leaving a board and transferring ownership.
- Deleting or recolouring labels.
- Reminders, comments and attachments.

## Technical Requirements

The technology, sign-in and test decisions are in `docs/adr/0001-tech-stack.md`. `TASK.md` holds the seed data and the verification contract, which must match exactly.

### Technology

- Use `Microsoft.FluentUI.AspNetCore.Components` 5.1.0 and `Aspire.Hosting.PostgreSQL` 17.0.2.
- One solution at the root, with projects in `src/`, including `src/TaskBoard.AppHost`, and tests in `tests/`.
- Build with `dotnet build`, test with `dotnet test`, start with `dotnet run --project src/TaskBoard.AppHost`.
- The database keeps its data and password between AppHost runs.
- Use a Fluent UI component wherever the library has one. The final message names each deviation and why.

### Security and data

- The server checks every API request: 401 when signed out, 404 for a board you are not on.
- A member attempting an owner-only action gets 403.
- The server refuses lists, cards, labels or assignees that belong to a different board.
- The server enforces the text limits too.
- The server detects stale saves and drags, so two simultaneous requests cannot both succeed.
- Boards, lists and cards are marked as removed, never deleted from the database.

## Comments

Landed with these points open:

- Firefox and Edge are untested.
- Keyboard focus still disappears after clearing a due date, removing a checklist item or member, "Restore", "Remove card", or saving a card into another list. "Visible focus" under Screens is therefore not fully met.
- After a lost server reply, retrying an add can create two, retrying a card save says someone else changed it, and a drag can say the card was not moved when it was.
- Text in an open card or rename form is lost if someone else removes that list and the board reloads.
- The first start may ask to trust a development certificate on Windows or macOS.
- Before any deployment: there is no rate limit, so a known email address can be kept locked, and the cookie keys are stored unencrypted.
