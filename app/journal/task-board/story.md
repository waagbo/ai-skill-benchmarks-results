# Story: Task board

Status: done
Category: enhancement

## Story

Small teams organise their work on a shared board, with cards in lists that they move as the work progresses. The owner of a board decides who is on it, and members plan, label, assign and track the cards. Removed cards can be brought back, so tidying a board loses nothing.

## Functional Requirements

### Sign-in

- Users sign in with email and password; without signing in, only the sign-in page is available.
- Every failed sign-in shows the same message, whether the email, the password or a lockout caused it.
- 5 wrong passwords lock an account for 5 minutes.
- A session ends after 15 minutes without a request to the server.
- A session ends 8 hours after sign-in, however active it is.
- Signing out ends that session, so a copy of its cookie no longer works.
- Signing out leaves the user's sessions in other browsers signed in.
- After a session ends, the next action leads to the sign-in page, and unsaved text is lost.

### Boards and members

- After signing in, users see the boards they own or are a member of, and can create one.
- Boards on the overview are ordered by name.
- The creator of a board is its only owner.
- A new board has no lists and no labels.
- Only the owner and members can see or change a board.
- Anyone else gets the same "not found" as for a board that doesn't exist.
- Members can do everything on a board except manage members and delete the board.
- Everyone on a board can see who else is on it.
- The owner adds a member by typing the email address of an existing user, in any letter case.
- Adding an address that no user has says so.
- Adding someone who is already on the board says so.
- The owner can remove members but cannot be removed.
- A removed member loses access with their next request and no longer shows on cards.
- Adding a removed member again brings their assignments back.
- Only the owner can delete a board, after confirming.
- A deleted board disappears for everyone and stays in the database.

### Lists

- A board's lists have one order, the same for everyone.
- Members can add a list at the end and rename a list.
- "Move left" and "Move right" in the list menu move a list one place.
- "Remove list" in the menu removes a list that has no cards on the board; archived cards don't count.
- Removing a list that has cards is refused with a message.

### Cards

- A card has a title, a description, labels, a due date, one checklist and assignees.
- A new card needs only a title and goes to the bottom of its list.
- A card on the board shows its labels, due date, checklist progress and assignees, as in `reference/board.png`.
- A finished checklist is shown in green.
- A card can have several assignees, all of them on the board.
- A due date has no time of day.
- A card is overdue from the day after its due date, by the date on the viewer's computer.
- An overdue card shows the word "overdue" as well as the colour, in every list.

### Card dialog

- Opening a card shows all its fields, as in `reference/card.png`.
- Changes to the card are stored only on Save, which also closes the dialog.
- Cancel and Escape close the dialog and discard changes without asking.
- Clicking outside the dialog does not close it.
- Checklist items can be added, ticked, renamed and removed.
- Labels and assignees can be put on a card and taken off.

### Labels

- Each board has its own labels.
- Members add and rename labels from the label picker in the card dialog.
- A label has one of the five colours in the reference: purple, amber, blue, pink or teal.
- A label name is unique on its board, ignoring letter case.
- Adding or renaming a label takes effect at once, even if the dialog is then cancelled.

### Moving cards

- Cards can be dragged within a list and between lists, including into an empty list.
- While a card is dragged, a marker shows where it will land.
- A card dropped on another card takes that card's place; one dropped below the last card goes to the bottom.
- Without a mouse, the list field in the card dialog moves a card to the bottom of another list.
- Reordering within a list needs dragging.
- Enter on a card opens it.

### Filter

- The text filter shows cards whose title or description contains the text, ignoring letter case.
- With several labels selected, cards with any of them show.
- With text and labels, a card must match the text and one of the labels.
- The number beside a list name counts the cards shown.
- A reload clears the filter.

### Archive

- "Remove card" archives the card at once, without asking.
- "Archived cards", beside "Members", shows each archived card's title and former list.
- An archived card opens read-only.
- Any member can restore an archived card, to the bottom of its former list.
- If that list was removed, restoring the card brings the list back as the last list.
- Nothing is deleted permanently: archived cards and removed boards, lists and checklist items stay in the database.

### Changes that meet

- Saving a card that someone else changed, moved or archived since it was opened is refused.
- The dialog then keeps the typed text and offers to reload the card.
- Dragging a card that someone else moved or archived is refused, and the board reloads with a message.
- Removing a list that has just received a card is refused.
- Adding a card to a list that was just removed is refused with a message.
- For list names and list order, the last change wins.
- Acting on a board that was just deleted says so and returns to the overview.
- Other people's changes show after a reload.

### Limits

- Board and list names have up to 100 characters.
- Label names have up to 50 characters.
- Card titles have up to 200 characters.
- Descriptions have up to 10,000 characters.
- Checklist items have up to 200 characters.
- Names, titles and checklist items cannot be empty or only spaces.
- The server refuses text that breaks these limits.
- The number of boards, lists, cards, members and labels is not limited.

### Screens

- A screen that is waiting for data shows that it is loading.
- An empty overview says there are no boards and offers to create one.
- An empty archive says that it is empty.
- A request that fails, or has no answer after 30 seconds, shows an error and keeps typed text.
- A failed move puts the card back.
- The screens follow `reference/` and work from 1024 pixels wide in current Chrome, Edge and Firefox.
- Everything works with the keyboard, except reordering within a list.

### What to build first

Sign in, open the seeded board, add a card, and find it there after a reload.

### Not in this version

- An audit record of who did what.
- Self-registration, password reset, email sending, a second factor or external sign-in.
- Creating users, other than the seeded ones.
- Live updates.
- Leaving a board, or handing over ownership.
- Renaming boards.
- Restoring deleted boards, or removed lists and checklist items, from the screen. A list returns only with a restored card.
- Removing or recolouring labels, and custom colours.
- Reminders.
- More than one checklist, reordering its items, or dates and assignees on items.
- Phone and tablet layouts.

## Technical Requirements

`TASK.md` is part of this story, and its verification contract is followed exactly. `reference/` shows the screens. `docs/adr/0001-tech-stack.md` decides technology, security and testing.

### Technology

- Drag with Fluent UI's `FluentDragContainer` and `FluentDropZone`, not `FluentSortableList`; correct ADR 0001 to match.
  - The reason: `FluentSortableList` 5.1.0 downloads SortableJS from unpkg.com at run time, although the ADR says it is bundled.
- Add no JavaScript libraries.
- Restore, build and test with `dotnet restore`, `dotnet build` and `dotnet test`.
- Start with `dotnet run --project src/TaskBoard.AppHost`.

### Login and security

- The session cookie is not persistent, and both session timeouts are settings enforced by the server.
- ASP.NET Core's [sliding expiration](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.authentication.cookies.cookieauthenticationoptions.slidingexpiration) renews only past half the window, so it does not give the 15-minute rule by itself.
- Everything else is as in ADR 0001.

### Seed data

- Seed the table in `TASK.md`, with the label colours and card order of `reference/board.png`.
- "Design the pricing page" gets the description and checklist in `reference/card.png`.
- Other checklists get made-up item texts, and other cards no description.
