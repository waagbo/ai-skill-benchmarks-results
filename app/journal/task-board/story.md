# Story: Task board

Status: done
Category: enhancement

## Story

A Trello-style task board for small teams. Members organise work as cards in lists, move the cards as the work progresses, and see labels, due dates, checklist progress and assignees at a glance. Only a board's members can see or change it.

## Functional Requirements

The words of this domain are explained in `GLOSSARY.md`. `TASK.md` holds the features and the verification contract, and `reference/` shows the look; follow both. This story adds to `TASK.md`, and its test ids and seed data stay unchanged.

### Signing in

- Users sign in with email and password; without signing in, only the sign-in page is available.
- Every failed sign-in shows the same message, which says that 5 wrong passwords lock sign-in for 5 minutes.
- A sign-in ends on sign-out, after 15 minutes without a request to the server, and 4 hours after it started.
- There is no "remember me".
- After sign-out, a copy of the sign-in cookie no longer works.
- When a sign-in has ended, the next request shows the sign-in page.

### Boards and members

- Any signed-in user can create a board and becomes its owner.
- A new board has no lists and no labels, and opens at once.
- A board has exactly one owner, its creator; ownership cannot be handed over.
- Only the owner adds and removes members, and deletes and restores the board.
- Members can do everything else.
- For anyone who is not a member, a board's address shows "Board not found", as for a board that does not exist.
- Every member can see who the members are.
- The owner adds a member by typing the email address of an existing user.
- An unknown email address gives the message that no user has it.
- The owner cannot be removed.
- Removing a member unassigns them from all cards on the board, archived cards included.
- Deleting a board asks for confirmation.
- A deleted board disappears for its members.
- The owner sees it under "Deleted boards" on the overview and can restore it with everything on it.

### Lists

- A new list goes to the right end.
- Members rename lists, and reorder them with "Move left" and "Move right" in the list's "…" menu.
- "Remove list" in that menu works only when the list has no cards; otherwise it says why.
- Archived cards do not count. Cards hidden by the filter do.

### Cards

- A new card gets a title and goes to the bottom of its list.
- The card dialog edits title, description, list, due date, labels, checklist and assignees.
- Nothing changed in the dialog is stored before Save, which saves and closes.
- Cancel and Esc close without saving or asking; a click outside does nothing.
- Choosing another list puts the card at the bottom of that list.
- "Remove card" archives the card in one click, without confirmation.
- "Archived cards" on the board shows each archived card's title and list, with "Restore".
- A restored card goes to the bottom of its list, or of the first list if its list was removed.
- On a board with no lists, "Restore" says to add a list first.

### Moving cards

- Cards can be dragged with the mouse within a list and between lists.
- Without a mouse, the list field in the card dialog moves a card to another list.
- With a filter on, a dropped card lands before the card it was dropped on, or else at the bottom.

### Labels

- Each board has its own labels, which any member creates and renames.
- A new label gets one of the five colours in the reference design, and the colour cannot change.
- Label names are unique on a board, ignoring case.
- Creating or renaming a label takes effect at once; adding it to or removing it from a card waits for Save.
- A label always shows its name.

### Checklist

- A card has one checklist, whose items can be added, ticked, renamed and removed.
- A new item goes last.
- A card with items shows its progress, such as "3 of 5", in green when all are ticked.
- The dialog shows the progress with a progress bar.

### Due dates and assignees

- A due date is a date without a time, and can be cleared.
- A card is overdue from the day after its due date, by the viewer's calendar, in every list.
- An overdue date is red and says "overdue".
- A date shows as "30 Dec", with the year when it is not the current year.
- A card can have several assignees, all members of the board.
- Assignees show as initials, with the full name as a tooltip and for screen readers.

### Filter

- Text matches card titles and descriptions, ignoring case.
- With several labels selected, cards with any of them show.
- With text and labels, a card must match both.
- The number beside a list's name counts the cards shown.
- A reload clears the filter.

### Two people at once

- Other people's changes appear after a reload.
- A card counts as changed when someone edits, moves, removes or restores it; other cards moving around it do not count.
- Saving a changed card is refused: the dialog says so, keeps what was typed, and offers "Reload".
- "Reload" shows the card as it is now, or closes the dialog and says the card was removed.
- Dragging a changed card is refused: the card goes back, with a message and "Reload".
- Renaming a list or label that someone else has renamed is refused the same way.
- "Remove card" works even on a changed card.
- Adding a card to a removed list is refused, with a message and "Reload".
- A removed member, or a member of a deleted board, gets "Board not found" at their next action.

### Limits

- Board and list names have 1 to 100 characters.
- Card titles and checklist items have 1 to 200 characters.
- Label names have 1 to 30 characters.
- Descriptions have up to 10,000 characters.
- Names and titles are trimmed of surrounding spaces.
- At sign-in, an email address has up to 254 characters and a password up to 128.
- The number of boards, lists, cards, labels, items and members has no limit.

### Screens

- A spinner shows while the app, the overview or a board loads.
- An overview with no boards says so and offers to create one.
- An empty archive says so.
- The forms for a new board, list or card close after adding; Enter submits and Esc closes them.
- A request that fails, or gets no answer in 10 seconds, shows a message with "Try again", and typed input stays.
- A drag that fails puts the card back.
- When the database comes back after an outage, the app works without a restart.
- Reloading or leaving the page discards unsaved input without asking.
- Everything except dragging works with the keyboard.
- Closing the card dialog returns focus to the card.
- The layout works from 1024 pixels wide in current Chrome, Edge and Firefox, with lists scrolling sideways.

### What to build first

Sign in as the seeded owner, open *Website relaunch*, add a card, and find it there after a reload and a restart.

### Not in this version

- An audit record.
- Self-registration, email sending and password reset.
- Live updates.
- Permanent deletion, or restoring removed lists and checklist items.
- Renaming boards, deleting labels, custom colours, handing over ownership, and leaving a board.
- Moving a card within its list without a mouse: the product owner decided the list field is enough.
- Dragging lists, dragging by touch, and a phone layout.
- Reminders, several checklists, and assignees or dates on checklist items.

## Technical Requirements

`docs/adr/0001-tech-stack.md` holds the decisions on platform, sign-in, data and tests. There is no `docs/architecture.md` or `docs/testing.md` yet.

### Running it

- `dotnet build` builds, `dotnet test` tests (with Docker running), and `dotnet run --project src/TaskBoard.AppHost` starts.
- Starting needs no trusted HTTPS development certificate.
- The database password stays the same across restarts, so the stored data opens again.
- The web application waits for the database before it serves requests.

### Login and security

- Sessions are stored in the database and checked on every request.
- Both session timeouts are settings.
- The cookie is non-persistent, HttpOnly, SameSite=Strict, and Secure outside Development.
- Passwords are hashed with PBKDF2-HMAC-SHA512 at 220,000 iterations ([OWASP](https://github.com/OWASP/CheatSheetSeries/blob/master/cheatsheets/Password_Storage_Cheat_Sheet.md)); Identity's default is 100,000.
- A Content Security Policy allows scripts only from the app itself and blocks framing by other sites.
- The server checks membership or ownership on every request, and that each list, card, label and assignee belongs to that board.

### Data

- Boards, lists, cards and checklist items are marked as removed, never deleted from the database.
- Each card has its own version, so reordering other cards causes no false refusals.
- The seed adds the five labels in their reference colours to the data in `TASK.md`.
- "Design the pricing page" gets the description and checklist items in `reference/card.png`; other checklists get invented items.

### Tests and documents

- Integration tests run against PostgreSQL 18 with Testcontainers, and cover the access rules and the refusals.
- Archived cards and deleted boards do not carry the `card` or `board-tile` test ids.
- `GLOSSARY.md` is updated: the owner's new rights, and "archived card".
